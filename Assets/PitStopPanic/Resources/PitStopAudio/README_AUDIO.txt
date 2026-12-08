PUT YOUR EPIDEMIC SOUND FILES HERE (.mp3, .wav or .ogg)

Name them exactly like this (the extension doesn't matter):

  MenuMusic     looping music for the menu, briefing and results
  RaceMusic     looping music while you're doing a pit stop
  Crowd         looping crowd / circuit atmosphere (optional)
  PassBy        ONE race car driving past (optional, plays every 5-12 s)

In the SFX folder (all optional), to replace a generated sound effect:
  WheelGun, Jack, Fit, Success, Error, Radio, Pickup, Click, Tick,
  Fuel, Blower, Spray, Wrench, Engine, Win, Fail, Inspect

Anything you don't add keeps its built-in generated sound.
When you press Play, the Console prints which files were found.

Tip: select each music file in Unity and set Load Type = Streaming
(and untick "Load In Background" is fine) to keep memory low.
Music volume: MenuVolume / RaceVolume in Scripts/Utility/AudioSynth.cs.
