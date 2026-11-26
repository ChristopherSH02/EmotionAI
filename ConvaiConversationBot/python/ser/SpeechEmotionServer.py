"""
Real-Time Speech Emotion Recognition Server for Unity
Sends JSON over UDP (default 127.0.0.1:5556).

Pipeline: microphone -> Silero VAD (finds utterances) -> wav2vec2 SER per utterance
Model: audeering/wav2vec2-large-robust-12-ft-emotion-msp-dim
       outputs arousal, dominance, valence in roughly 0..1
       license CC-BY-NC-SA 4.0 (research / non-commercial use)

Packets sent:
  {"type": "speech_start", "t": ...}
  {"type": "speech_end",   "t": ...}
  {"type": "speech_emotion", "arousal": a, "valence": v, "dominance": d,
   "duration": seconds, "latency_ms": ms, "t": ...}
  {"type": "keepalive", "speaking": bool, "t": ...}   (every KEEPALIVE_INTERVAL s)
"""

import json
import queue
import socket
import time

import numpy as np
import sounddevice as sd
import torch
import torch.nn as nn
from silero_vad import load_silero_vad
from transformers import Wav2Vec2Processor
from transformers.models.wav2vec2.modeling_wav2vec2 import (
    Wav2Vec2Model,
    Wav2Vec2PreTrainedModel,
)

# ========== CONFIGURATION ==========
UNITY_IP = "127.0.0.1"
UNITY_PORT = 5556
INPUT_DEVICE = None          # None = choose in the picker window (or system default). Can also be a number or part of a name.
ASK_FOR_DEVICE = True        # show a microphone picker window at startup when INPUT_DEVICE is None

VAD_THRESHOLD = 0.5          # speech probability needed to count a chunk as speech
END_SILENCE_S = 0.4          # silence that ends an utterance
MIN_UTTERANCE_S = 0.6        # shorter utterances are ignored ("mm", coughs)
MAX_UTTERANCE_S = 15.0       # force-cut very long utterances
KEEPALIVE_INTERVAL = 1.0
PRINT_RESULTS = True

# Push-to-talk gating (Unity's PushToTalkSignal.cs sends {"type": "ptt", "down": true/false} here).
# While Unity sends these, only speech recorded while T is held is analysed, and the result is sent
# right when T is released. Without them (Unity not running, hands-free mode), the VAD above is used.
CONTROL_PORT = 5557
PTT_TIMEOUT_S = 3.0          # no PTT message (Unity heartbeat is 1 s) for this long = fall back to VAD
# ====================================

SR = 16000
CHUNK = 512                  # Silero VAD expects 512-sample chunks at 16 kHz
MODEL_NAME = "audeering/wav2vec2-large-robust-12-ft-emotion-msp-dim"


# --- Model definition from the audeering model card ---
class RegressionHead(nn.Module):
    def __init__(self, config):
        super().__init__()
        self.dense = nn.Linear(config.hidden_size, config.hidden_size)
        self.dropout = nn.Dropout(config.final_dropout)
        self.out_proj = nn.Linear(config.hidden_size, config.num_labels)

    def forward(self, features):
        x = self.dropout(features)
        x = torch.tanh(self.dense(x))
        x = self.dropout(x)
        return self.out_proj(x)


class EmotionModel(Wav2Vec2PreTrainedModel):
    def __init__(self, config):
        super().__init__(config)
        self.config = config
        self.wav2vec2 = Wav2Vec2Model(config)
        self.classifier = RegressionHead(config)
        self.init_weights()

    def forward(self, input_values):
        hidden = self.wav2vec2(input_values)[0].mean(dim=1)
        return hidden, self.classifier(hidden)


def pick_input_device():
    """Small window listing microphones. Returns a device index, or None for the Windows default."""
    import tkinter as tk

    hostapis = sd.query_hostapis()
    devices = [(i, d) for i, d in enumerate(sd.query_devices()) if d["max_input_channels"] > 0]
    # Each mic is listed once per Windows audio API; show only the MME entries to avoid duplicates.
    mme = [(i, d) for i, d in devices if hostapis[d["hostapi"]]["name"] == "MME"]
    if mme:
        devices = mme
    default_in = sd.default.device[0]

    choice = {"index": None}
    root = tk.Tk()
    root.title("Speech Emotion Server - choose microphone")
    tk.Label(root, text="Click your microphone, then press the button (or double-click it):"
             ).pack(padx=12, pady=(12, 4), anchor="w")

    listbox = tk.Listbox(root, width=70, height=min(max(len(devices), 3), 12), font=("Segoe UI", 10))
    for row, (i, d) in enumerate(devices):
        is_default = i == default_in
        listbox.insert("end", f"{d['name']}{'   [Windows default]' if is_default else ''}")
        if is_default:
            listbox.selection_set(row)
    listbox.pack(padx=12, fill="both", expand=True)

    def use(_event=None):
        sel = listbox.curselection()
        if sel:
            choice["index"] = devices[sel[0]][0]
        root.destroy()

    listbox.bind("<Double-Button-1>", use)
    root.bind("<Return>", use)
    tk.Button(root, text="Use this microphone", command=use).pack(pady=12)
    root.mainloop()
    return choice["index"]


class SpeechEmotionServer:
    def __init__(self, input_device=None):
        self.input_device = input_device
        name = sd.query_devices(input_device, "input")["name"]
        print(f"Microphone: {name}")
        print("Loading models (first run downloads ~700 MB)...")
        self.device = "cuda" if torch.cuda.is_available() else "cpu"
        self.processor = Wav2Vec2Processor.from_pretrained(MODEL_NAME)
        self.model = EmotionModel.from_pretrained(MODEL_NAME).to(self.device).eval()
        self.vad = load_silero_vad()
        self.sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        self.audio_q = queue.Queue()

        self.speaking = False
        self.buffer = []
        self.silent_chunks = 0
        self.last_send = 0.0

        # Push-to-talk control channel from Unity (non-blocking, polled in run()).
        self.ctrl = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        self.ctrl.bind((UNITY_IP, CONTROL_PORT))
        self.ctrl.setblocking(False)
        self.last_ptt_msg = 0.0
        self.ptt_down = False
        self.first_speech = None     # buffer index of the first / last chunk the VAD marked as speech
        self.last_speech = None

        # Warm-up so the first real utterance isn't slow
        self.analyze(np.zeros(SR, dtype=np.float32))
        print(f"SER ready on {self.device}")

    def send(self, data):
        data["t"] = time.time()
        self.sock.sendto(json.dumps(data).encode(), (UNITY_IP, UNITY_PORT))
        self.last_send = data["t"]

    def analyze(self, audio):
        x = self.processor(audio, sampling_rate=SR)["input_values"][0].reshape(1, -1)
        x = torch.from_numpy(x).to(self.device)
        with torch.no_grad():
            arousal, dominance, valence = self.model(x)[1][0].tolist()
        return arousal, dominance, valence

    def on_audio(self, indata, frames, time_info, status):
        if status:
            print(f"Audio status: {status}")
        self.audio_q.put(indata[:, 0].copy())

    def end_utterance(self):
        audio = np.concatenate(self.buffer)
        self.speaking, self.buffer, self.silent_chunks = False, [], 0
        self.vad.reset_states()
        self.send({"type": "speech_end"})
        self.analyze_and_send(audio)

    def analyze_and_send(self, audio):
        duration = len(audio) / SR
        if duration < MIN_UTTERANCE_S:
            return

        t0 = time.perf_counter()
        arousal, dominance, valence = self.analyze(audio)
        latency_ms = (time.perf_counter() - t0) * 1000

        self.send({
            "type": "speech_emotion",
            "arousal": arousal,
            "valence": valence,
            "dominance": dominance,
            "duration": duration,
            "latency_ms": latency_ms,
        })
        if PRINT_RESULTS:
            print(f"[{duration:4.1f}s] arousal={arousal:.2f}  valence={valence:.2f}  "
                  f"dominance={dominance:.2f}   (analysis {latency_ms:.0f} ms)")

    def process_chunk(self, chunk):
        p = self.vad(torch.from_numpy(chunk), SR).item()

        if p > VAD_THRESHOLD:
            if not self.speaking:
                self.speaking = True
                self.send({"type": "speech_start"})
                if PRINT_RESULTS:
                    print("... speaking")
            self.buffer.append(chunk)
            self.silent_chunks = 0
        elif self.speaking:
            self.buffer.append(chunk)
            self.silent_chunks += 1
            if self.silent_chunks * CHUNK / SR >= END_SILENCE_S:
                self.end_utterance()

        if self.speaking and len(self.buffer) * CHUNK / SR >= MAX_UTTERANCE_S:
            self.end_utterance()

    # ---------- Push-to-talk gating ----------

    def ptt_active(self):
        return time.time() - self.last_ptt_msg < PTT_TIMEOUT_S

    def poll_control(self):
        while True:
            try:
                data, _ = self.ctrl.recvfrom(256)
            except (BlockingIOError, OSError):
                return
            try:
                msg = json.loads(data)
            except ValueError:
                continue
            if msg.get("type") != "ptt":
                continue

            if not self.ptt_active():
                print("Push-to-talk signal from Unity: analysing only while T is held")
                if self.speaking:   # drop a half-finished VAD utterance
                    self.speaking, self.buffer, self.silent_chunks = False, [], 0
                    self.send({"type": "speech_end"})
            self.last_ptt_msg = time.time()

            down = bool(msg.get("down"))
            if down and not self.ptt_down:
                self.ptt_press()
            elif not down and self.ptt_down:
                self.ptt_release()

    def ptt_press(self):
        self.ptt_down = self.speaking = True
        self.buffer, self.first_speech, self.last_speech = [], None, None
        self.vad.reset_states()
        self.send({"type": "speech_start"})
        if PRINT_RESULTS:
            print("... T held")

    def ptt_release(self):
        self.ptt_down = self.speaking = False
        self.send({"type": "speech_end"})
        if self.first_speech is None:
            if PRINT_RESULTS:
                print("(T released, no speech detected)")
            return
        # Keep only the part where the VAD heard speech, plus one chunk of margin on each side.
        start = max(0, self.first_speech - 1)
        end = min(len(self.buffer), self.last_speech + 2)
        self.analyze_and_send(np.concatenate(self.buffer[start:end]))

    def process_chunk_ptt(self, chunk):
        if not self.ptt_down:
            return
        if len(self.buffer) * CHUNK / SR >= MAX_UTTERANCE_S:
            return   # analyse at most the first MAX_UTTERANCE_S of a very long hold
        self.buffer.append(chunk)
        if self.vad(torch.from_numpy(chunk), SR).item() > VAD_THRESHOLD:
            index = len(self.buffer) - 1
            if self.first_speech is None:
                self.first_speech = index
            self.last_speech = index

    def run(self):
        print(f"Sending to {UNITY_IP}:{UNITY_PORT}. Push-to-talk control on port {CONTROL_PORT}. "
              f"Ctrl+C to quit.\n")
        with sd.InputStream(samplerate=SR, channels=1, dtype="float32",
                            blocksize=CHUNK, device=self.input_device, callback=self.on_audio):
            while True:
                self.poll_control()
                if self.ptt_down and not self.ptt_active():
                    print("Push-to-talk signal lost: back to voice detection")
                    self.ptt_down = self.speaking = False
                    self.buffer = []
                    self.send({"type": "speech_end"})
                try:
                    chunk = self.audio_q.get(timeout=0.1)
                    if len(chunk) == CHUNK:
                        if self.ptt_active():
                            self.process_chunk_ptt(chunk)
                        else:
                            self.process_chunk(chunk)
                except queue.Empty:
                    pass
                if time.time() - self.last_send >= KEEPALIVE_INTERVAL:
                    self.send({"type": "keepalive", "speaking": self.speaking})


if __name__ == "__main__":
    import sys
    if "--list-devices" in sys.argv:
        print(sd.query_devices())
        sys.exit(0)
    device = INPUT_DEVICE
    if device is None and ASK_FOR_DEVICE:
        device = pick_input_device()
    try:
        SpeechEmotionServer(device).run()
    except KeyboardInterrupt:
        print("\nServer stopped")
