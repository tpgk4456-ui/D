# Procedural project audio

All 21 WAVs are original synthesized signals made by `lowpoly_reels/make_sfx.py`.
There are no downloaded recordings, samples, or third-party audio licenses.
The project may use, modify, and distribute these generated sounds without attribution.

From the repository root (PowerShell):

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe' -b --factory-startup --python-exit-code 1 -P lowpoly_reels/make_sfx.py -- --out vr_project/EyesOnTheLight/Assets/_Project/Audio
```

Add `--check-only` after the output path to validate existing files without resynthesis.
`sfx_validation.json` records durations, peak levels, RMS energy, endpoint differences,
and SHA-256 hashes. Outputs use deterministic per-name seeds, 44,100 Hz mono PCM16,
and -3 dBFS peak headroom. Short effects have 8 ms fades; loops have a smooth wrap,
an exact zero-valued seam, and a 5 ms taper on both sides of the seam.

`ArtImport.OnPreprocessAudio` preserves sample rate and disables mono normalization.
Ambience loops stream as Vorbis; the barrel loop uses Vorbis compressed in memory;
other effects use PCM with decompression on load.

`SceneBuilder` imports these files and builds `Resources/GameAudio.asset`. That catalog
keeps the clips in player builds and supplies default warnings for runtime stage patterns.
Gains and warning mappings live in `GameAudio`. Warnings use logarithmic 3D attenuation
(3 m minimum, 70 m maximum); UI and ambience use 2D sources. Longer warning clips play
slightly faster to finish their fade within the obstacle's existing telegraph window.
