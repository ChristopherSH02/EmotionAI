"""UDP monitor: shows what the FER and SER servers send, without Unity.

Usage (from the Unity project folder, any Python 3, no extra packages):
    python\\fer\\.venv\\Scripts\\python.exe python\\udp_monitor.py

It listens on the ports Unity normally uses, so CLOSE IT BEFORE entering Play Mode
(only one program can listen on a port). Stop it with Ctrl+C.

Output is plain text with labels (no colour). Repeated FER packets with the same dominant
emotion are not printed one by one; a status line every few seconds shows packet counts, so you
can see that both servers are alive even when nothing changes.
"""
import json
import select
import socket
import sys
import time

HOST = "127.0.0.1"
FER_PORT = 5555
SER_PORT = 5556
STATUS_EVERY_S = 5.0


def open_socket(port, name):
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    try:
        sock.bind((HOST, port))
    except OSError as e:
        print(f"ERROR: cannot listen on port {port} for {name} ({e}).")
        print("Is Unity in Play Mode, or another udp_monitor already running? Close it and try again.")
        sys.exit(1)
    sock.setblocking(False)
    return sock


def stamp():
    return time.strftime("%H:%M:%S") + f".{int(time.time() * 1000) % 1000:03d}"


def describe_fer(p, last):
    """Returns a line to print, or None when nothing interesting changed."""
    if not p.get("face"):
        key = ("no face",)
        text = "no face visible"
    else:
        emotions = p.get("emotions") or {}
        dominant = p.get("dominant_emotion", "?")
        total = sum(emotions.values()) or 1.0
        top = sorted(emotions.items(), key=lambda kv: kv[1], reverse=True)[:3]
        shares = ", ".join(f"{'>' if name == dominant else ' '}{name} {100 * value / total:.0f}%"
                           for name, value in top)
        key = ("face", dominant)
        text = f"dominant {dominant:<8} | {shares}"
    if key == last.get("fer"):
        return None
    last["fer"] = key
    return f"FER {text}"


def describe_ser(p):
    kind = p.get("type")
    if kind == "speech_start":
        return "SER speech START"
    if kind == "speech_end":
        return "SER speech END"
    if kind == "speech_emotion":
        return (f"SER RESULT arousal={p.get('arousal', 0):.2f} valence={p.get('valence', 0):.2f} "
                f"dominance={p.get('dominance', 0):.2f} ({p.get('duration', 0):.1f}s utterance, "
                f"analysis {p.get('latency_ms', 0):.0f} ms)")
    if kind == "keepalive":
        return None   # counted in the status line
    return f"SER unknown packet type: {kind}"


def main():
    fer = open_socket(FER_PORT, "FER")
    ser = open_socket(SER_PORT, "SER")
    print(f"Listening: FER on {HOST}:{FER_PORT}, SER on {HOST}:{SER_PORT}. Ctrl+C to quit.")
    print("Close this monitor before entering Play Mode in Unity.\n")

    counts = {"FER": 0, "SER": 0}
    last = {}
    next_status = time.time() + STATUS_EVERY_S

    while True:
        ready, _, _ = select.select([fer, ser], [], [], 0.5)
        for sock in ready:
            name = "FER" if sock is fer else "SER"
            try:
                data, _ = sock.recvfrom(65535)
            except OSError:
                continue
            counts[name] += 1
            try:
                packet = json.loads(data)
            except ValueError:
                print(f"{stamp()}  {name} BAD PACKET (not JSON): {data[:80]!r}")
                continue
            line = describe_fer(packet, last) if name == "FER" else describe_ser(packet)
            if line:
                print(f"{stamp()}  {line}")

        if time.time() >= next_status:
            fer_state = "receiving" if counts["FER"] else "NO DATA"
            ser_state = "receiving" if counts["SER"] else "NO DATA"
            print(f"{stamp()}  status (last {STATUS_EVERY_S:.0f}s): "
                  f"FER {counts['FER']} packets [{fer_state}], SER {counts['SER']} packets [{ser_state}]")
            counts = {"FER": 0, "SER": 0}
            next_status = time.time() + STATUS_EVERY_S


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        print("\nMonitor stopped")
