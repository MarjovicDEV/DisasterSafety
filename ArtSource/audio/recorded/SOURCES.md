# Recorded sound sources

Every file here is a recording made by a person (real objects and a real instrument), not synthesised or generated. All are CC0 (https://creativecommons.org/publicdomain/zero/1.0/): free to use, change and ship, with no credit required. `../prepare_recorded.py` turns them into the game's WAV files.

## kenney-ui-audio/

From "UI Audio" by Kenney Vleugels, https://kenney.nl/assets/ui-audio (downloaded on 2026-11-26; the pack's `License.txt` is kept here). Only the eleven files the game uses are kept.

| File | Game sound |
| --- | --- |
| click2.ogg | sfx_click (most taps) |
| click5.ogg | sfx_type (typing a name) |
| rollover2.ogg | sfx_back |
| rollover5.ogg | sfx_open |
| rollover6.ogg | sfx_confirm (Start, Next, Finish) |
| switch21.ogg | sfx_locked |
| switch28.ogg | sfx_toggle |
| rollover3.ogg | sfx_sparkle |
| rollover1.ogg | sfx_soon |
| click1.ogg | sfx_star |
| switch22.ogg | sfx_opened ("Normal is open!") |

## freesound/

Freesound's public HQ preview (128 kbps MP3), downloaded on 2026-11-26. The page states Creative Commons 0.

| File | Original | Game sound |
| --- | --- | --- |
| 537253_Tetoszka_ukulele-short-theme-hq.mp3 | "Ukulele short theme" by Tetoszka, https://freesound.org/people/Tetoszka/sounds/537253/ | Music/Ukulele Short Theme.wav (Level Completed) |
| 217486_sbyandiji_short-alarm-bell-in-school-hall-hq.mp3 | "Short Alarm bell in school hall (some clock ticks etc).aif" by sbyandiji, https://freesound.org/people/sbyandiji/sounds/217486/ (a real alarm bell recorded in a UK school hall). Freesound's public HQ preview (VBR MP3 about 182 kbps, 44.1 kHz stereo, 19.82 s), downloaded on 2026-11-27; the lossless AIFF needs a Freesound login. CC0 1.0. | Sfx/sfx_fire_bell.wav (the Fire Bell) |
| 669484_xkeril_light-rain-on-roof-hq.mp3 | "Light rain on roof" by xkeril, https://freesound.org/people/xkeril/sounds/669484/ (light rain on a metal roof, recorded from a window with a Zoom H5 and SGH-6 mic). Freesound's public HQ preview (MP3, 48 kHz stereo, 61.2 s, 1.1 MB), downloaded on 2026-12-02; the original is a 16.9 MB WAV. CC0 1.0. | Sfx/sfx_rain_light.wav (light Rain loop) |
| 521773_MrFossy_indoors-shed-rain-on-tin-roof-01-hq.mp3 | "Indoors_Shed_RainOnTinRoof_01.wav" by MrFossy, https://freesound.org/people/MrFossy/sounds/521773/ (rain on the tin roof of a garden shed, recorded with a Tascam DR-40x in Sydney). Freesound's public HQ preview (MP3, 48 kHz stereo, 95.0 s, 2.2 MB), downloaded on 2026-12-02; the original is a 52.2 MB WAV. CC0 1.0. | Sfx/sfx_rain_heavy.wav (heavy Rain on a tin roof loop) |
| 109485_BudJillett_wind-gusts-late-autumn-hq.mp3 | "Wind-Gusts-late-autumn.wav" by BudJillett, https://freesound.org/people/BudJillett/sounds/109485/ (field recording in a New England pine forest during 20+ mph gusts). Freesound's public HQ preview (MP3, 48 kHz stereo, 306.1 s, 7.0 MB), downloaded on 2026-12-02; the original is a 56.1 MB WAV. CC0 1.0. | Sfx/sfx_wind.wav (Wind with gusts loop) |

The user approved each of the three Typhoon loops (page URL, author, licence, length and file size) on 2026-12-02 before it was downloaded. `prepare_recorded.py typhoon` trims each one to a seamless loop: light rain 5.0-26.5 s, heavy rain 62.0-87.5 s and wind 80.0-114.0 s, mixed to mono, the tail crossfaded into the head (1.5 s, 1.5 s and 2.0 s) so the loops are 20, 24 and 32 seconds long, and matched to -28, -23 and -26 LUFS as 44.1 kHz mono WAV.
