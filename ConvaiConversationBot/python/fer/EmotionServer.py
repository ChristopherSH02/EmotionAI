"""
Real-Time Facial Emotion Recognition Server for Unity
Sends JSON over UDP (default 127.0.0.1:5555).

Changes vs. original are marked with  # CHANGED
  - keep-alive: re-sends current state at least every KEEPALIVE_INTERVAL seconds
  - "face" flag: sends face=false when no face is detected (instead of going silent)
  - dominant emotion marked with ">" in the preview window (not colour only)
"""

import os

# Force CPU, reduce TF warnings
os.environ['CUDA_VISIBLE_DEVICES'] = '-1'
os.environ['TF_CPP_MIN_LOG_LEVEL'] = '2'
# Make TF >= 2.16 use Keras 2 (tf-keras) so fer's model loads. Harmless on older TF.
os.environ['TF_USE_LEGACY_KERAS'] = '1'

import cv2
import socket
import json
import time
from fer import FER
import threading
from collections import deque

EMOTIONS = ['angry', 'disgust', 'fear', 'happy', 'sad', 'surprise', 'neutral']


class EmotionServer:
    def __init__(self, unity_ip="127.0.0.1", unity_port=5555, fps=5,
                 smoothing_window=3, enable_display=True,
                 analysis_resolution=(320, 240), change_threshold=3.0,
                 emotion_amplification=1.5, neutral_suppression=0.7,
                 emotion_modifiers=None, keepalive_interval=1.0, camera_index=0):

        self.unity_ip = unity_ip
        self.unity_port = unity_port
        self.fps = fps
        self.send_interval = 1.0 / fps
        self.smoothing_window = smoothing_window
        self.enable_display = enable_display
        self.analysis_resolution = analysis_resolution
        self.change_threshold = change_threshold
        self.emotion_amplification = emotion_amplification
        self.neutral_suppression = neutral_suppression
        self.keepalive_interval = keepalive_interval  # CHANGED
        self.last_send_time = 0.0                     # CHANGED

        if emotion_modifiers is None:
            raise ValueError("emotion_modifiers required: must provide all 7 emotions")
        if set(emotion_modifiers.keys()) != set(EMOTIONS):
            raise ValueError(f"emotion_modifiers must contain exactly: {set(EMOTIONS)}")
        self.emotion_modifiers = emotion_modifiers

        disabled = [k for k, v in emotion_modifiers.items() if v == 0]
        if disabled:
            print(f"Disabled emotions (will always be 0%): {', '.join(disabled)}")

        self.sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        self.cap = cv2.VideoCapture(camera_index)
        if not self.cap.isOpened():
            raise RuntimeError("Cannot access camera")
        self.cap.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
        self.cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
        ret, _ = self.cap.read()
        if not ret:
            raise RuntimeError("Camera opened but cannot read frames")

        try:
            self.fer_detector = FER(mtcnn=False)
        except Exception:  # CHANGED (was bare except)
            self.fer_detector = FER(mtcnn=True)

        self.current_emotion_data = self._no_face_packet()
        self.last_sent_data = None
        self.emotion_history = deque(maxlen=smoothing_window)
        self.running = False
        self.frame_buffer = deque(maxlen=1)

        print("Emotion server initialized")
        print(f"  - FPS: {fps}, Smoothing: {smoothing_window}, Threshold: {change_threshold}%")
        print(f"  - Amplification: {emotion_amplification}x, Neutral suppression: {neutral_suppression}x")
        print(f"  - Keep-alive every {keepalive_interval}s")
        non_default = {k: v for k, v in emotion_modifiers.items() if v != 1.0}
        if non_default:
            print(f"  - Modified emotions: {non_default}")

    # CHANGED: packet used when no face is detected
    @staticmethod
    def _no_face_packet():
        return {
            "face": False,
            "dominant_emotion": "none",
            "emotions": {e: 0.0 for e in EMOTIONS},
            "timestamp": time.time(),
        }

    def normalize_emotions(self, emotions_dict):
        normalized = {k.lower(): float(v) for k, v in emotions_dict.items()}
        for emotion in EMOTIONS:
            normalized.setdefault(emotion, 0.0)
        return normalized

    def apply_emotion_modifiers(self, emotions):
        return {name: value * self.emotion_modifiers.get(name, 1.0)
                for name, value in emotions.items()}

    def amplify_emotions(self, emotions):
        amplified = emotions.copy()
        if amplified['neutral'] > 20:
            amplified['neutral'] *= self.neutral_suppression
        for emotion in amplified:
            if emotion != 'neutral' and amplified[emotion] > 5:
                amplified[emotion] *= self.emotion_amplification
        for emotion in amplified:
            if amplified[emotion] > 10:
                amplified[emotion] = amplified[emotion] ** 1.1
        return amplified

    def analyze_frame(self, frame):
        try:
            small_frame = cv2.resize(frame, self.analysis_resolution)
            result = self.fer_detector.detect_emotions(small_frame)
            if result:
                emotions_pct = {k: v * 100 for k, v in result[0]['emotions'].items()}
                return self.amplify_emotions(
                    self.apply_emotion_modifiers(self.normalize_emotions(emotions_pct)))
            return None
        except Exception as e:
            print(f"Analysis error: {e}")
            return None

    def smooth_emotions(self, new_emotions):
        self.emotion_history.append(new_emotions)
        return {name: sum(f[name] for f in self.emotion_history) / len(self.emotion_history)
                for name in new_emotions}

    def has_significant_change(self, new_data):
        if self.last_sent_data is None:
            return True
        # CHANGED: keep-alive
        if time.time() - self.last_send_time >= self.keepalive_interval:
            return True
        # CHANGED: face appeared / disappeared
        if new_data['face'] != self.last_sent_data['face']:
            return True
        if new_data['dominant_emotion'] != self.last_sent_data['dominant_emotion']:
            return True
        for emotion, new_val in new_data['emotions'].items():
            if abs(new_val - self.last_sent_data['emotions'].get(emotion, 0)) > self.change_threshold:
                return True
        return False

    def send_to_unity(self, data):
        try:
            if self.has_significant_change(data):
                self.sock.sendto(json.dumps(data).encode(), (self.unity_ip, self.unity_port))
                self.last_sent_data = data
                self.last_send_time = time.time()  # CHANGED
        except Exception as e:
            print(f"Send error: {e}")

    def capture_thread(self):
        while self.running:
            ret, frame = self.cap.read()
            if ret:
                self.frame_buffer.append(frame)
            time.sleep(0.01)

    def analysis_thread(self):
        while self.running:
            if self.frame_buffer:
                emotions = self.analyze_frame(self.frame_buffer[-1])

                if emotions:
                    smoothed = self.smooth_emotions(emotions)
                    data = {
                        "face": True,  # CHANGED
                        "dominant_emotion": max(smoothed, key=smoothed.get),
                        "emotions": smoothed,
                        "timestamp": time.time(),
                    }
                else:
                    # CHANGED: report "no face" instead of staying silent
                    self.emotion_history.clear()
                    data = self._no_face_packet()

                self.current_emotion_data = data
                self.send_to_unity(data)

            time.sleep(self.send_interval)

    def display_thread(self):
        while self.running:
            if self.frame_buffer:
                frame = self.frame_buffer[-1].copy()
                data = self.current_emotion_data

                if not data['face']:
                    cv2.putText(frame, "NO FACE", (10, 30), cv2.FONT_HERSHEY_SIMPLEX,
                                0.8, (255, 255, 255), 2)
                else:
                    y = 30
                    for emotion, value in sorted(data['emotions'].items()):
                        is_dom = emotion == data['dominant_emotion']
                        # CHANGED: ">" marker + thicker bar, not colour alone
                        text = f"{'>' if is_dom else ' '} {emotion}: {value:.1f}%"
                        cv2.putText(frame, text, (10, y), cv2.FONT_HERSHEY_SIMPLEX,
                                    0.6, (255, 255, 255), 2)
                        bar_h = 14 if is_dom else 6
                        cv2.rectangle(frame, (210, y - 5 - bar_h), (210 + int(value * 2), y - 5),
                                      (255, 255, 255), -1)
                        y += 30

                cv2.imshow('Emotion Detection (Press Q to quit)', frame)
                if cv2.waitKey(1) & 0xFF == ord('q'):
                    self.running = False
                    break

    def start(self):
        print(f"\nStarting server -> {self.unity_ip}:{self.unity_port}")
        print("Press Q in the preview window (or Ctrl+C) to quit\n")
        self.running = True

        threading.Thread(target=self.capture_thread, daemon=True).start()
        threading.Thread(target=self.analysis_thread, daemon=True).start()

        try:
            if self.enable_display:
                # OpenCV windows are most reliable on the main thread
                self.display_thread()
            else:
                while self.running:
                    time.sleep(1)
        except KeyboardInterrupt:
            pass
        self.cleanup()

    def cleanup(self):
        print("\nShutting down...")
        self.running = False
        time.sleep(0.5)
        if self.cap.isOpened():
            self.cap.release()
        cv2.destroyAllWindows()
        self.sock.close()
        print("Server stopped")


if __name__ == "__main__":
    # ========== CONFIGURATION ==========
    UNITY_IP = "127.0.0.1"
    UNITY_PORT = 5555
    CAMERA_INDEX = 0

    UPDATE_RATE = 5
    SMOOTHING_WINDOW = 3
    CHANGE_THRESHOLD = 3.0
    KEEPALIVE_INTERVAL = 1.0

    # 0 = disabled, 1.0 = default, >1.0 = boosted, <1.0 = reduced
    EMOTION_MODIFIERS = {
        'angry': 1.0,
        'disgust': 1.3,
        'fear': 0.5,
        'happy': 1.0,
        'sad': 1.0,
        'surprise': 0.9,
        'neutral': 1.0,
    }

    EMOTION_AMPLIFICATION = 1.5
    NEUTRAL_SUPPRESSION = 0.9   # M5: was 0.7; a resting face tied neutral vs sad (~45/45 %)
    ENABLE_DISPLAY = True
    # ====================================

    try:
        EmotionServer(
            unity_ip=UNITY_IP,
            unity_port=UNITY_PORT,
            fps=UPDATE_RATE,
            smoothing_window=SMOOTHING_WINDOW,
            enable_display=ENABLE_DISPLAY,
            analysis_resolution=(320, 240),
            change_threshold=CHANGE_THRESHOLD,
            emotion_amplification=EMOTION_AMPLIFICATION,
            neutral_suppression=NEUTRAL_SUPPRESSION,
            emotion_modifiers=EMOTION_MODIFIERS,
            keepalive_interval=KEEPALIVE_INTERVAL,
            camera_index=CAMERA_INDEX,
        ).start()
    except KeyboardInterrupt:
        print("\nInterrupted by user")
    except Exception as e:
        import traceback
        print(f"\nError: {e}")
        traceback.print_exc()
