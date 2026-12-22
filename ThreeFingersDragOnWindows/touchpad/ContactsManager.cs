using System;
using System.Collections.Generic;
using System.Diagnostics;
using ThreeFingersDragEngine.utils;
using ThreeFingersDragOnWindows.utils;
using WinRT.Interop;

namespace ThreeFingersDragOnWindows.touchpad;

public class ContactsManager {
    private readonly List<TouchpadContact> _lastContacts = new();
    private readonly HandlerWindow _source;

    private long _lastInput;

    private readonly IntPtr _hwnd;
    private IntPtr _oldWndProc;

    // Frame reconstruction for the four-finger double tap.
    // Hybrid touchpads send one contact per report sharing the same Scan Time; the first
    // report of the scan carries the Contact Count, the rest carry Contact Count 0.
    private readonly List<TouchpadContact> _frameContacts = new();
    private uint _frameReportedCount;
    private uint _frameScan;
    private bool _frameActive;
    private long _frameStartMs;

    public ContactsManager(HandlerWindow source){
        _source = source;

        _hwnd = WindowNative.GetWindowHandle(_source);
        _oldWndProc = Interop.SetWndProc(_hwnd, WindowProcess);
    }

    public void InitializeSource(){
        var touchpadExists = TouchpadHelper.Exists();
        Debug.WriteLine("Touchpad exists: " + touchpadExists);

        var success = touchpadExists && TouchpadHelper.RegisterInput(_hwnd);

        _source.OnTouchpadInitialized(touchpadExists, success);
    }

    // WindowProc Listener
    private IntPtr WindowProcess(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam){
        switch(message){
            case TouchpadHelper.WM_INPUT:
                var contacts = TouchpadHelper.ParseInput(lParam);
                if(contacts == null) break;
                RegisterTouchpadContacts(contacts);
                OnReportForTap(contacts, TouchpadHelper.LastContactCount, TouchpadHelper.LastScanTime);
                break;
        }

        return Interop.CallWindowProc(_oldWndProc, hwnd, message, wParam, lParam);
    }


    // Contacts managements (drag engine: accumulates contacts until a ContactId repeats)
    private void RegisterTouchpadContacts(TouchpadContact[] contacts){
        //_source.OnTouchpadContact(contacts);
        // On some touchpads, contacts are sent one by one
        foreach(var contact in contacts) RegisterTouchpadContact(contact);
    }

    private void RegisterTouchpadContact(TouchpadContact contact){
        long now = Ctms(); // one timestamp per contact

        foreach(var lastContact in _lastContacts){
            if(lastContact.ContactId == contact.ContactId){
                // A contact is registered twice: send the event with the list of all contacts
                if(now - _lastInput < 50)
                    // If contacts have all been released for a long time, cancel the last contact list
                    _source.OnTouchpadContact(_lastContacts.ToArray());
                _lastContacts.Clear();
                break;
            }
        }

        _lastInput = now;
        // Add the contact to the list
        _lastContacts.Add(contact);
    }

    // Frame reconstruction (double tap): groups reports by Scan Time/Contact Count.
    private void OnReportForTap(TouchpadContact[] contacts, uint reportedCount, uint scanTime){
        long nowMs = Environment.TickCount64;

        // A new scan started: flush a possibly incomplete previous frame.
        if(_frameActive && scanTime != _frameScan) FlushFrame(nowMs);

        if(contacts.Length == 0){
            if(_frameActive) FlushFrame(nowMs);
            _source.OnTapContactCount(0, nowMs);
            return;
        }

        if(!_frameActive){
            _frameActive = true;
            _frameScan = scanTime;
            _frameContacts.Clear();
            _frameReportedCount = 0;
            _frameStartMs = nowMs;
        }

        foreach(var c in contacts) _frameContacts.Add(c);
        if(reportedCount > 0) _frameReportedCount = reportedCount;

        // The frame is complete once we collected the reported number of contacts
        // (also works for full-report touchpads where all contacts arrive in one report).
        if(_frameReportedCount > 0 && _frameContacts.Count >= _frameReportedCount) FlushFrame(nowMs);
    }

    private void FlushFrame(long nowMs){
        if(!_frameActive) return;
        _frameActive = false;
        int count = _frameContacts.Count;
        long frameStart = _frameStartMs;
        // If a frame stayed pending too long (missing reports), use the current time.
        if(nowMs - frameStart > 100) frameStart = nowMs;
        _frameContacts.Clear();
        _frameReportedCount = 0;
        if(count > 0) _source.OnTapContactCount(count, frameStart);
    }

    private long Ctms(){
        return new DateTimeOffset(DateTime.UtcNow).ToUnixTimeMilliseconds();
    }
}
