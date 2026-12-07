Version 1.1.0.7 keeps one picture in reserve in the display (frame latency 2) and keeps the display thread off efficiency cores (MMCSS, no power throttling): a late wake-up of the display thread no longer leaves the previous picture on screen. Pictures that fit the window exactly are drawn 1:1, others are scaled with a cubic filter.

Download and run OMTplay-1.1.0.7-Setup-x64.exe on Windows x64.

---

Version 1.1.0.6 fixes the refresh-rate estimate of the new display: it could lock onto a wrong value at start (e.g. 112 Hz on a 50 Hz screen) and then show only part of the pictures. Now the median of the last 31 refresh intervals is used.

Download and run OMTplay-1.1.0.6-Setup-x64.exe on Windows x64.

---

Version 1.1.0.5: the video buffer grows automatically (2 to 6 pictures) when a network stream arrives in bursts, and pictures are no longer dropped because of a single burst. Display statistics are written to %LocalAppData%\OMTplay\video-stats.log every 5 seconds.

Download and run OMTplay-1.1.0.5-Setup-x64.exe on Windows x64.

---

Version 1.1.0.4 replaces the video display: pictures are now shown in step with the monitor (Direct3D swapchain, small jitter buffer, GPU scaling). A 50p source on a 50 Hz monitor shows every picture exactly once, so smooth motion such as a scrolling teleprompter no longer stutters.

Download and run OMTplay-1.1.0.4-Setup-x64.exe on Windows x64. The .NET runtime and playback dependencies are included.

---

Version 1.1.0.3 adds combined OMT/NDI playback, automatic input meters for up to eight channels, selectable stereo/mono monitoring, receive quality settings and the optional HTTP API (default port 25901).

Includes API password/show controls, an English API Help window and OMT receive-bandwidth display. NDI bandwidth remains n/a.

Download and run OMTplay-1.1.0.3-Setup-x64.exe on Windows x64. The .NET runtime and playback dependencies are included.
