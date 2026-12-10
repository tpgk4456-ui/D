Fixed both defects: the white patch came from sheet-light overexposure; the mouth curl came from triangles clipping through the beard. All AWE mouths now use a centred, symmetric vertical opening.

Re-exported four FBXs and regenerated the [review sheet](/C:/Users/USER/orchestra-test/vr_project/EyesOnTheLight/.orchestra/art_v2/expressions_sheet_review.png) and distance image. Blender QA and all 15 expression round-trips pass. Triangle counts, brows, eyes, rigid parts and import settings are preserved.

Existing warnings are documented. Unity tests weren’t run; scene builder files and `_preview_copy` were untouched.