using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Timers;
using ThreeFingersDragEngine.utils;
using ThreeFingersDragOnWindows.utils;

namespace ThreeFingersDragOnWindows.threefingersdrag;

public class FourFingersDrag {

    public const int RELEASE_FINGERS_THRESHOLD_MS = 30; // Windows Precision Touchpad sends contacts about every 10ms

    private readonly DistanceManager _distanceManager = new();
    private readonly FingersCounter _fingersCounter = new();
    private readonly TemporalAccelerator _temporalAccelerator = new();
    private readonly FourFingerDoubleTapDetector _doubleTapDetector = new();
    private readonly System.Timers.Timer _dragEndTimer = new();
    private readonly System.Threading.Timer _tapReleaseTimer; // silence watchdog for the double tap
    private volatile bool _isDragging;

    public FourFingersDrag(){
        _dragEndTimer.AutoReset = false;
        _dragEndTimer.Elapsed += OnTimerElapsed;
        _tapReleaseTimer = new System.Threading.Timer(OnTapReleaseTimer, null, Timeout.Infinite, Timeout.Infinite);
    }

    public void OnTouchpadContact(TouchpadContact[] oldContacts, TouchpadContact[] contacts, long elapsed){
        bool areContactsIdsCommons = FingersCounter.AreContactsIdsCommons(oldContacts, contacts);
        // "fingers released" must mean contacts actually changed/dropped, not just a slow frame (>threshold)
        bool hasFingersReleased = elapsed > RELEASE_FINGERS_THRESHOLD_MS && !areContactsIdsCommons;
        if(hasFingersReleased) _temporalAccelerator.Reset();
        Debug.WriteLine("\nTFD: " + string.Join(", ", oldContacts.Select(c => c.ToString())) + " | " + string.Join(", ", contacts.Select(c => c.ToString())) + " | " + elapsed);

        (_, Point longestDistDelta, float longestDist2D) = _distanceManager.GetLongestDist2D(oldContacts, contacts, hasFingersReleased);
        (int fingersCount, int shortDelayMovingFingersCount, int longDelayMovingFingersCount, int originalFingersCount) = _fingersCounter.CountMovingFingers(contacts, areContactsIdsCommons, longestDist2D, hasFingersReleased);

        Debug.WriteLine("    fingers: " + fingersCount + ", original: " + originalFingersCount + ", moving: " + shortDelayMovingFingersCount + "/" + longDelayMovingFingersCount + ", dist: " + longestDist2D);

        if(fingersCount >= 4 && areContactsIdsCommons && longDelayMovingFingersCount == 4 && originalFingersCount == 4 && !_isDragging){
            // Start dragging
            _isDragging = true;
            _doubleTapDetector.NotifyDragStarted();
            Debug.WriteLine("    START DRAG, Left click down");
            MouseOperations.MouseClick(MouseOperations.MOUSEEVENTF_MIDDLEDOWN);

        }else if((shortDelayMovingFingersCount < 3 || (originalFingersCount != 4 && originalFingersCount >= 3)) && _isDragging){
            // Stop dragging
            // Condition over originalFingersCount to catch cases where the drag has continued with only two or four fingers
            Debug.WriteLine("    STOP DRAG, Left click up");
            StopDrag();

        }else if(fingersCount >= 3 && originalFingersCount == 4 && areContactsIdsCommons && _isDragging){
            // Dragging
            if(App.SettingsData.FourFingersDragCursorMove){
                Debug.WriteLine("    MOVING, (x, y) = (" + longestDistDelta.x + ", " + longestDistDelta.y + ")");

                _temporalAccelerator.Update((float) elapsed);
                Point delta = DistanceManager.ApplySpeedAndAcc(longestDistDelta, (int) elapsed, App.SettingsData.FourFingersDragCursorSpeed, App.SettingsData.FourFingersDragCursorAcceleration);
                delta = _temporalAccelerator.Apply(delta, App.SettingsData.FourFingersDragCursorAcceleration);
                MouseOperations.ShiftCursorPosition(delta.x, delta.y);

                _dragEndTimer.Stop();
                _dragEndTimer.Interval = GetReleaseDelay();
                _dragEndTimer.Start();
            }
        }
    }

    // Called for every reconstructed touchpad frame (contact count + frame start time) to detect
    // the four-finger double tap. Frames with 4 contacts that last <= 300 ms and do not drag are taps.
    public void OnTapFrame(int contactCount, long frameStartMs){
        if(!App.SettingsData.FourFingersDoubleTapScreenshot){
            _doubleTapDetector.Reset();
            return;
        }

        int maxGapMs = Math.Clamp(App.SettingsData.FourFingersDoubleTapScreenshotInterval, 100, 1000);
        if(_doubleTapDetector.OnFrame(contactCount, frameStartMs, _isDragging, maxGapMs)) FireDoubleTap();

        // Arm the silence watchdog: ends the 4-contact run when frames stop arriving (fingers lifted).
        if(_doubleTapDetector.InRun) _tapReleaseTimer.Change(FourFingerDoubleTapDetector.RELEASE_SILENCE_MS, Timeout.Infinite);
    }

    private void OnTapReleaseTimer(object state){
        if(!App.SettingsData.FourFingersDoubleTapScreenshot){
            _doubleTapDetector.Reset();
            return;
        }
        if(_doubleTapDetector.OnSilence(Environment.TickCount64, _isDragging)) FireDoubleTap();
    }

    private void FireDoubleTap(){
        Debug.WriteLine("    FOUR-FINGER DOUBLE TAP: pressing Win+Shift+S");
        KeyboardOperations.SendScreenshotShortcut();
    }

    private void OnTimerElapsed(object source, ElapsedEventArgs e){
        if(_isDragging){
            Debug.WriteLine("    STOP DRAG FROM TIMER, Left click up");
            StopDrag();
        }
    }

    private void StopDrag(){
        _isDragging = false;
        _temporalAccelerator.Reset();
        MouseOperations.MouseClick(MouseOperations.MOUSEEVENTF_MIDDLEUP);
    }

    private int GetReleaseDelay(){
        // Delay after which the click is released if no input is detected
        return App.SettingsData.FourFingersDragAllowReleaseAndRestart ? Math.Max(App.SettingsData.FourFingersDragReleaseDelay, RELEASE_FINGERS_THRESHOLD_MS) : RELEASE_FINGERS_THRESHOLD_MS;
    }

}
