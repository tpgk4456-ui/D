Implemented and staged all six FBXs in [Models](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/art_v2/Models). The requested Blender command completed without exceptions; all six assets pass QA and FBX round-trip checks.

| Asset | Tris | Pivot | Unity orientation |
|---|---:|---|---|
| Oar_Prop | 124 | Shaft centre of mass | 2.4 m along Z; blade +Z |
| Mooring_Stake | 506 | Stake base at sand level | +Y upright; separate `Stake` (38) and `Coil` (468) |
| Mooring_Knot | 276 | Knot centre | Loose end points −Z, slightly downward; place at Y=0.55 m |
| Net_Pile | 586 | Ground centre | 2.6 m along X, 1.0 m along Z; +Y up |
| Basket | 416 | Base centre | Opening +Y |
| Crowd | 3,396 | Ground centre | 9.65 m spread along X; walking chiefly +X |

I inspected the material, random-colour, wireframe, [scale comparison](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/art_v2/review/Scene0_scale.png), and 40/60 m crowd renders. Fixed sleeve/hand overlap and a net opening that exposed the hidden oar.

No `accept=` overrides were needed. Only the intentional oar/knot centre-pivot warnings remain. All 218 pre-existing staged model/review files are unchanged; Unity `Assets` was untouched.

[QA report](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/art_v2/export_report.json)