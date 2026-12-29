Version 1.1.0.10: the program is now called **FastVideo OMT Player** (before: OMT / NDI Player, OMTplay) and has the look of the FastVideo programs. An installed OMTplay is updated and its settings are taken over.

Fixed:
- Settings were lost with every new version (API, password, automatic start).
- Sound stayed off after the sound device was changed or unplugged, or when none existed at the start.
- Sound delay grew up to about 240 ms over time and packets were cut off, because sender and sound card run on different clocks.
- A source that disappeared was not reported, and the source list jumped to another source. Now: NO SIGNAL, the source stays selected and continues by itself when it is back.
- An NDI connection error ended the playback with a message box.
- Automatic start could take the wrong source, because it used the first one found. It waits now, and a source can be chosen by name.
- Message boxes no longer hold up an unattended start (API port in use, NDI not available).
- NDI time display showed a six-digit number of hours.
- The screen could go to sleep during playback.
- Fullscreen on a second monitor with another scaling was not sharp.
- The keys N, P and F did not work after choosing a source.
- A damaged settings file prevented the start.

New: double-click on the picture for fullscreen, the audio selection is remembered, event log %LocalAppData%\OMTplay\omtplay.log.

Download and run FastVideoOMTPlayer-Setup-1.1.0.10.exe on Windows x64.

---

Version 1.1.0.9: the program window has one fixed size and opens centred on the screen. It can no longer be maximised or stretched (Win+Up, double-click on the title bar), which used to leave the controls in the wrong place. Fullscreen works as before.

Download and run OMTplay-1.1.0.9-Setup-x64.exe on Windows x64.

---

Version 1.1.0.8 recognises interlaced sources (OMT interlaced flag, NDI woven frames) and shows them deinterlaced: each frame is split into its two fields, which are shown one after the other at the full field rate (bob, top field first). The status shows e.g. 1080i50 instead of 1080p25.

Download and run OMTplay-1.1.0.8-Setup-x64.exe on Windows x64.

---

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
