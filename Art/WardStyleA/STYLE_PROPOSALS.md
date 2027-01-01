# Proposed changes to ART_STYLE.md, from real results
Approved by the owner on 2027-01-01 and added to ART_STYLE.md as version 1.1. Kept here as the record of why.

1. **Eyes from the side.** Text says one, every sheet and the room show two. Proposed: "two short bars from the side, one pixel apart, close to the facing edge; none from the back".
2. **Green hat.** Text says upturned tip, the sheet shows a tip hooking down. Proposed: keep the text. It gives green the clearest outline of the four.
3. **Blue hat.** "Swept brim" needs a number. Proposed: "the front or right end of the brim sits at least three pixels higher than the other end, in every facing". Below that blue and violet look the same.
4. **Orange hat.** Proposed: "a cone that widens into the band; the curl hangs open on the opposite side from the other three when seen from the front".
5. **Casting.** Proposed: "the wand must be visible outside the robe outline in every facing; the sleeve never reaches more than about 16 pixels from the foot anchor; frame three is the way back to idle and never reaches further than frame one".
6. **Near and far.** Proposed: "the wand stays in the same hand in all facings. The near arm catches the light, the far arm and far boot are one value darker. West is never a plain mirror of east".
7. **Walk contacts.** Proposed: "no two frames may have the same pixels below the belt; the boot behind is one value darker".
8. **Robe colours.** Blue, green and orange robes are one step deeper than the first try, because the light value came too close to their own spell. Used: blue 3f6ae6, green 70ac34, orange ea7416.
9. **Specks.** Proposed technical check: no enclosed transparent gap of 12 pixels or fewer, no cloth pixel without a cloth neighbour.

## About the process
- PixelLab is used for ideas, rooms and enemies. At 32 pixels its mages had the right feeling but uneven pixels, and the four facings did not agree. The mages are therefore drawn by hand on one shared set of parts.
- Ask for a figure on a canvas about 6 pixels larger than the figure.
- Reviewers give the same picture a few points more or less. Trust the named defects more than the number, and use a new reviewer every round who does not see earlier scores.
- Two reviewers can ask for opposite things (front casting wand: in front of the robe, then outside it, then straight down, then outward). Judge at real size in the room, not enlarged.
