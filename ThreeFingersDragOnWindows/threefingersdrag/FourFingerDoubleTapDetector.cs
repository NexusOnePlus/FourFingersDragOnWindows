using System;

namespace ThreeFingersDragOnWindows.threefingersdrag;

// Detects a double tap with four fingers from the raw touchpad contact count.
// A "tap" is a short 4-contact interval that is followed by a real release (<=1 contact)
// and where no drag started. The double tap fires when the second tap is released.
public class FourFingerDoubleTapDetector {
    public const int MAX_TAP_DURATION_MS = 250; // max time four fingers may stay down for a tap
    public const int COOLDOWN_MS = 500;         // ignore new double taps right after one fired

    private long _downStartMs = -1;   // when the current 4-contact run started
    private long _firstTapUpMs = -1;  // when the first short tap was released
    private long _lastTriggerMs = -1; // last time a double tap fired
    private bool _dragOccurredDuringRun;

    public bool Update(int contactCount, long nowMs, bool isDragging, int maxGapMs){
        if(contactCount > 4){
            _downStartMs = -1;
            _firstTapUpMs = -1;
            _dragOccurredDuringRun = false;
            return false;
        }

        if(contactCount == 4){
            if(_downStartMs < 0){
                _downStartMs = nowMs;
                _dragOccurredDuringRun = false;
            }
            return false;
        }

        // Fewer than four contacts. Wait for a real release (<=1 contact) so a
        // 4 -> 3 -> 4 jitter while resting fingers is not mistaken for a tap.
        if(contactCount >= 2) return false;
        if(_downStartMs < 0) return false;

        long durationMs = nowMs - _downStartMs;
        _downStartMs = -1;

        if(isDragging || _dragOccurredDuringRun || durationMs > MAX_TAP_DURATION_MS){
            _dragOccurredDuringRun = false;
            _firstTapUpMs = -1;
            return false;
        }

        // Completed a short 4-finger tap that did not drag.
        if(_firstTapUpMs >= 0 && nowMs - _firstTapUpMs <= maxGapMs){
            _firstTapUpMs = -1;
            if(_lastTriggerMs >= 0 && nowMs - _lastTriggerMs < COOLDOWN_MS) return false;
            _lastTriggerMs = nowMs;
            return true;
        }

        // This tap becomes the first tap of a new pair (stale first tap is replaced).
        _firstTapUpMs = nowMs;
        return false;
    }

    // Call when a middle-button drag actually starts, so that run is never treated as a tap.
    public void NotifyDragStarted(){
        _dragOccurredDuringRun = true;
    }

    public void Reset(){
        _downStartMs = -1;
        _firstTapUpMs = -1;
        _dragOccurredDuringRun = false;
    }
}
