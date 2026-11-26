# Python emotion servers (FER + SER)

Two small servers send emotion data to Unity over UDP on this PC:

| Server | Input | Sends to | Folder |
|---|---|---|---|
| FER (facial emotion) | webcam | `127.0.0.1:5555` | `fer/` |
| SER (speech emotion) | microphone | `127.0.0.1:5556` | `ser/` |

Each server has its **own** virtual environment (`.venv`), because TensorFlow (FER) and PyTorch (SER) conflict. The `.venv` folders are git-ignored; everyone creates their own.

These steps were tested on Windows 11 with Python 3.12.7 on 2026-11-26.

## 1. Install Python 3.12 (once)

1. Download **Python 3.12 (64-bit)** from python.org. Do not use 3.13 or newer: the FER server's TensorFlow does not support it.
2. Run the installer with the default options. Keep "tcl/tk and IDLE" ticked: the SER server opens a small tkinter window to pick the microphone.
3. Open a **new** terminal and check: `py -3.12 --version` should print `Python 3.12.x`.

## 2. Create the two environments (once)

Run from the Unity project folder (`ConvaiConversationBot/`, the folder that contains `Assets/` and `python/`). Expect large downloads (TensorFlow and PyTorch, several GB) and 10–30 minutes.

```
py -3.12 -m venv python\fer\.venv
python\fer\.venv\Scripts\python.exe -m pip install --upgrade pip
python\fer\.venv\Scripts\python.exe -m pip install -r python\fer\requirements-py312.txt

py -3.12 -m venv python\ser\.venv
python\ser\.venv\Scripts\python.exe -m pip install --upgrade pip
python\ser\.venv\Scripts\python.exe -m pip install -r python\ser\requirements.txt
```

The requirements files pin two versions on purpose. Do not remove the pins:
- FER: `setuptools<81`, because the `fer` package imports `pkg_resources`, which setuptools 81 removed.
- SER: `transformers<5`, because transformers 5 breaks the custom emotion model class in `SpeechEmotionServer.py`.

`python/fer/requirements.txt` is a fallback for Python 3.10, only needed if the 3.12 setup fails.

## 3. Run the servers

Use two terminals, both in the Unity project folder.

**FER:**
```
python\fer\.venv\Scripts\python.exe python\fer\EmotionServer.py
```
A webcam preview window opens with emotion labels on your face. The strongest emotion is marked with `>`. Press **Q** in the preview window to stop. Only one program can use the webcam at a time.

**SER:**
```
python\ser\.venv\Scripts\python.exe python\ser\SpeechEmotionServer.py
```
A window lists the microphones. Pick your **headset** by name (not "Microsoft Sound Mapper", and not a Meta Quest or Steam virtual mic). The first start downloads the speech model (about 1.2 GB) and needs internet. After that, the terminal prints one line per sentence, for example:
```
[ 1.9s] arousal=0.30  valence=0.46  dominance=0.31   (analysis 502 ms)
```
Stop it with Ctrl+C.

**Push-to-talk mode:** while Unity is in Play Mode with push-to-talk, it sends the T key state to SER on UDP port **5557** (`PushToTalkSignal` component). SER then prints `Push-to-talk signal from Unity: analysing only while T is held` and analyses only what you say while holding T, sending the result as soon as T is released. Without that signal (Unity not running, or hands-free mode), SER listens all the time and detects sentences by itself.

Tips:
- Wear headphones and use a quiet room. Without the push-to-talk signal, SER listens all the time, so speakers, other people talking and room noise all count as "speech".
- Harmless warnings you can ignore: Hugging Face "symlinks" / "HF_TOKEN" warnings, TensorFlow deprecation warnings, `torch.jit.load is deprecated`.

## 4. Use them with Unity

1. Start both servers first.
2. Open `Assets/Scenes/Convai.unity` and enter Play Mode. The `EmotionSystem` object receives both streams; the on-screen debug panel shows `FER server: CONNECTED` and `SER server: CONNECTED`.
3. The first 3 sentences in each Play Mode session set your personal voice baseline.

## 5. Check the servers without Unity: `udp_monitor.py`

```
python\fer\.venv\Scripts\python.exe python\udp_monitor.py
```
Shows what both servers send, as plain text: FER changes in the dominant emotion, SER speech start/end and each result, plus a status line every 5 s with packet counts (`receiving` / `NO DATA`). Uses only the Python standard library, so any Python 3 works.

**Close it (Ctrl+C) before entering Play Mode**: it listens on the same ports as Unity (5555, 5556), and only one program can do that at a time.
