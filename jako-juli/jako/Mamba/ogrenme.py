"""Jako's local online cue learner. Pipes only, no sensor or file access."""
import base64
import struct
import sys

import numpy as np


# A separate 4 -> 6 -> 4 network per confirmed visual class or sound motif.
# Context: hunger, thirst, exploration, stress. Targets: food, water, play, none.
# A count followed by 58 little-endian float32 weights travels with the bird.
HEADER = struct.Struct("<i5f")
COUNT = struct.Struct("<I")
INITIAL = np.zeros(58, dtype=np.float64)
INITIAL[:30] = np.random.default_rng(42).uniform(-0.45, 0.45, 30)
INITIAL[36::7] = (-1.5, -1.5, -1.5, 0.0)


def respond(packet):
    label, credit, *context = HEADER.unpack_from(packet)
    state = packet[HEADER.size:]
    if label not in range(-2, 3) or not all(0 <= v <= 1 for v in [credit, *context]):
        raise ValueError("Invalid input")
    if state:
        count = COUNT.unpack_from(state)[0]
        weights = np.frombuffer(state, dtype="<f4", offset=4).astype(np.float64)
        if weights.size != 58 or not np.all(np.abs(weights) <= 6):
            raise ValueError("Invalid weights")
    else:
        count, weights = 0, INITIAL.copy()
    hidden = weights[:30].reshape(6, 5)
    output = weights[30:].reshape(4, 7)
    x = np.r_[np.array(context) * 2 - 1, 1.]
    h = np.tanh(hidden @ x)
    inputs = np.r_[h, 1.]
    logits = output @ inputs
    probs = np.exp(logits - logits.max())
    probs /= probs.sum()
    if label == -2:
        return probs.astype("<f4").tobytes()

    # Ambiguous events split evidence across the eligible cues. Backpropagate
    # once for the completed opportunity, never once per camera frame.
    target = np.zeros(4)
    if label >= 0:
        target[label] = credit
    target[3] = 1 - target[:3].sum()
    delta = target - probs
    grad = (output[:, :6].T @ delta) * (1 - h * h)
    output += 0.23 * np.outer(delta, inputs)
    hidden += 0.08 * np.outer(grad, x)
    np.clip(weights, -6, 6, out=weights)
    return COUNT.pack(min(count + 1, 1000000000)) + weights.astype("<f4").tobytes()


if __name__ == "__main__":
    print("JAKO-ML-1", flush=True)
    for line in sys.stdin.buffer:
        result = respond(base64.b64decode(line.strip(), validate=True))
        print(base64.b64encode(result).decode("ascii"), flush=True)
