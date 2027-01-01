# mage_violet / r01 / south idle
- Brief: PIXELLAB.md prompt A, south, 32 px figure in a 64 x 64 cell, anchor (32,56).
- References sent to PixelLab: front pose of Mage_Violet, violet mage of 01_Ward (cropped).
- Generation 1: create_image_pro 32 x 32, seed 1101, job 525e29f4, 64 candidates, 10 generations. Good silhouettes, figure only 27 px.
- Generation 2: create_image_pro 38 x 38, seed 1102, job 66635f72, 36 candidates, 15 generations. Chosen: candidate 13 (29 px).
- Problems seen in candidate 13: face outline and robe seams broken by single pixels, two blacks mixed in the outline, buckles one or two stray pixels, wand almost invisible, boots without material, no hands.
- Clean-up: redrawn pixel by pixel as layers (boots, body, two sleeves, wand, hat), one outline colour, three violets, square buckles, readable wand and hand, boots, 32 px tall.
- Raster check: evidence/check_idle_S.json, no errors, no warnings.
