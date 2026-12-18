"""
Turntable photo capture for photogrammetry.
Turns the stepper DEGREES at a time and takes a photo after each move. After each
full circle it pauses so you can move the camera to a new height (RINGS circles
in total). Each run saves 001.jpg, 002.jpg, ... in a new scan_N folder, then
builds scan_N.usdz with HelloPhotogrammetry.

Sharper photos for a high-torque (jerky) motor:
  - After each move it waits until the picture stops changing (the object has
    stopped wobbling), instead of a fixed timer.
  - It takes several shots and keeps the sharpest one.

Setup (once):   pip3 install opencv-python pyserial
Find camera:    python3 turntable_capture.py --test
Run:            python3 turntable_capture.py
"""

import glob
import os
import subprocess
import sys
import time

import cv2
import serial

# ---- settings -------------------------------------------------------------
PORT = None          # None = auto-find the Arduino, or e.g. "/dev/cu.usbmodem1101"
CAMERA_INDEX = 0     # USB camera
WIDTH, HEIGHT = 3264, 2448   # 4:3 = widest view; camera falls back if unsupported
DEGREES = 5          # must match DEGREES in turntable.ino (5 = 72 photos per circle)
RINGS = 1            # one circle, camera stays put

# Waiting for the object to stop wobbling after each move
SETTLE_MIN = 1.0     # always wait at least this long (seconds)
SETTLE_MAX = 6.0     # never wait longer than this
STILL_THRESHOLD = 1.5   # how little the picture may change to count as "still" (lower = stricter)
STILL_CHECKS = 3     # this many still frames in a row = settled

# Picking the sharpest shot
SHOTS_PER_ANGLE = 4  # takes this many, keeps the sharpest

OUTPUT_DIR = os.getcwd()   # current folder; each run makes scan_1, scan_2, ...
# ---------------------------------------------------------------------------

# HelloPhotogrammetry
PHOTOGRAMMETRY = ("/Users/bella/Downloads/Creature-Scanner/Capstone/"
                  "HelloPhotogrammetry 2026-09-23 22-07-34/Products/usr/local/bin/HelloPhotogrammetry")
SCAN_OPTIONS = ["-d", "medium",       # detail: preview / reduced / medium / full / raw
                "-o", "sequential",   # photos were taken in order around the object
                "-f", "high"]         # better for plain surfaces like clay


def open_camera(index):
    backend = cv2.CAP_AVFOUNDATION if sys.platform == "darwin" else cv2.CAP_ANY
    cam = cv2.VideoCapture(index, backend)
    if not cam.isOpened():
        return None
    cam.set(cv2.CAP_PROP_FRAME_WIDTH, WIDTH)
    cam.set(cv2.CAP_PROP_FRAME_HEIGHT, HEIGHT)
    for _ in range(30):  # let exposure / white balance / focus settle
        cam.read()
    # Lock focus so every photo matches (ignored if the camera
    # or macOS doesn't allow it; use CameraController to lock them instead).
    cam.set(cv2.CAP_PROP_AUTOFOCUS, 0)
    return cam


def fresh_frame(cam):
    for _ in range(5):   # throw away buffered (old) frames
        cam.grab()
    ok, frame = cam.read()
    return frame if ok else None


def small_gray(frame):
    """Tiny grayscale copy, for fast comparisons."""
    g = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
    return cv2.GaussianBlur(cv2.resize(g, (320, 240)), (5, 5), 0)


def wait_until_still(cam):
    """Wait until the picture stops changing (object done wobbling)."""
    start = time.time()
    time.sleep(SETTLE_MIN)
    prev = None
    still = 0
    while time.time() - start < SETTLE_MAX:
        ok, frame = cam.read()
        if not ok:
            continue
        cur = small_gray(frame)
        if prev is not None:
            change = cv2.absdiff(cur, prev).mean()
            still = still + 1 if change < STILL_THRESHOLD else 0
            if still >= STILL_CHECKS:
                return time.time() - start
        prev = cur
    return SETTLE_MAX  # gave up waiting; take the photo anyway


def sharpness(frame):
    """Higher = sharper (variance of the Laplacian)."""
    g = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
    return cv2.Laplacian(g, cv2.CV_64F).var()


def sharpest_frame(cam):
    best, best_score = None, -1
    for _ in range(SHOTS_PER_ANGLE):
        frame = fresh_frame(cam)
        if frame is None:
            continue
        s = sharpness(frame)
        if s > best_score:
            best, best_score = frame, s
    return best, best_score


def test_cameras():
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    for i in range(5):
        cam = open_camera(i)
        if cam is None:
            continue
        frame = fresh_frame(cam)
        cam.release()
        if frame is not None:
            path = os.path.join(OUTPUT_DIR, f"camera_test_{i}.jpg")
            cv2.imwrite(path, frame)
            h, w = frame.shape[:2]
            print(f"Camera {i}: {w}x{h}, sharpness {sharpness(frame):.0f} -> {path}")
    print("Open the test photos, then set CAMERA_INDEX to your USB camera's number.")


def find_port():
    if PORT:
        return PORT
    ports = glob.glob("/dev/cu.usbmodem*") + glob.glob("/dev/cu.usbserial*") \
        + glob.glob("/dev/cu.wchusbserial*") + glob.glob("/dev/ttyACM*") \
        + glob.glob("/dev/ttyUSB*")
    if not ports:
        sys.exit("Arduino not found. Plug it in, or set PORT at the top of this script.")
    return ports[0]


def send(ard, cmd, expect):
    ard.write(cmd.encode())
    deadline = time.time() + 30
    while time.time() < deadline:
        line = ard.readline().decode(errors="ignore").strip()
        if line == expect:
            return
    sys.exit(f"No '{expect}' reply from Arduino. Is turntable.ino uploaded?")


def connect_arduino():
    port = find_port()
    print(f"Arduino on {port}")
    ard = serial.Serial(port, 9600, timeout=1)
    # Arduino restarts when the port opens: wait for it, then say hello until it answers
    start = time.time()
    while time.time() - start < 10:
        line = ard.readline().decode(errors="ignore").strip()
        if line in ("READY", "OK"):
            ard.reset_input_buffer()
        ard.write(b"r")
        if ard.readline().decode(errors="ignore").strip() == "OK":
            print("Arduino connected")
            return ard
    sys.exit("Arduino isn't answering. Upload turntable.ino (not the older sketch), "
             "check the board/port in the Arduino IDE, then try again.")


def main():
    if "--test" in sys.argv:
        test_cameras()
        return

    cam = open_camera(CAMERA_INDEX)
    if cam is None:
        sys.exit(f"Camera {CAMERA_INDEX} not found. Run with --test to find it.")

    ard = connect_arduino()

    n = 1
    while os.path.exists(os.path.join(OUTPUT_DIR, f"scan_{n}")):
        n += 1
    folder = os.path.join(OUTPUT_DIR, f"scan_{n}")
    try:
        os.makedirs(folder, exist_ok=True)
    except PermissionError:
        sys.exit(f"No permission to save in {OUTPUT_DIR}. In Finder, select the folder, "
                 "press Cmd+I, and give yourself 'Read & Write' under Sharing & Permissions.")

    shots = 360 // DEGREES
    total = shots * RINGS
    count = 0
    for ring in range(1, RINGS + 1):
        if ring > 1:
            input(f"\nRing {ring - 1} done. Move the camera to height #{ring} "
                  f"(aim it at the object), then press Enter...")
            for _ in range(30):  # let the camera adjust to the new view
                cam.read()
        for i in range(shots):
            waited = wait_until_still(cam)
            frame, score = sharpest_frame(cam)
            if frame is None:
                sys.exit("Camera stopped sending pictures.")
            count += 1
            name = f"{count:03d}.jpg"
            cv2.imwrite(os.path.join(folder, name), frame,
                        [cv2.IMWRITE_JPEG_QUALITY, 95])
            note = "  (still wobbling, raise SETTLE_MAX)" if waited >= SETTLE_MAX else ""
            print(f"Saved {name} ({count}/{total})  settled {waited:.1f}s  sharpness {score:.0f}{note}")
            send(ard, "m", "DONE")   # next angle (last move returns to start)

    cam.release()
    ard.close()

    print(f"\nDone! {total} photos in {folder}")
    print("Building 3D model...")
    subprocess.run([PHOTOGRAMMETRY, folder, folder + ".usdz", *SCAN_OPTIONS], check=True)
    print(f"Model saved: {folder}.usdz")


if __name__ == "__main__":
    main()