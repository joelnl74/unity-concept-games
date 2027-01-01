# Review 2: gameplay and style pass

1 January 2027. One reviewer for the art and one for the code. Neither had worked on the game or saw the other's report. The fights were played by a test player with real key presses and mouse moves, and about ninety more were simulated. No person has played this version yet.

## Art: before and after

The new version was easier to read on nearly every question. Seven problems were left and have been changed:

| Problem | Change |
|---|---|
| The text on screen was lost against the fight | Dark plates behind it, wave text moved to the side |
| The brute was too dark | Two steps lighter, with a light rim |
| Typed elements looked like marks on an enemy | On a plate in the colour of the mage |
| Warnings went under a crowd | The line and a larger sign are drawn over the figures |
| You could not see how large a hit was | A circle of the exact size that fades |
| The aim circle was hard to see | In your colour, thicker, over the figures |
| Two rune circles at once | One, and only for combos you are part of |

## Code: what was wrong

| Problem | Change |
|---|---|
| A friend could stand still and never cast | A friend does not cast while dodging and picks a spell that fits |
| Friends took marks you wanted | They count your mark first, and choose a smaller spell if a large one would take it |
| The combo hint pointed at the wrong enemy | The hint and the spell use the same calculation |
| Chain lightning cancelled the pull of Lodestone | Fixed, with a test |
| Slow floors ignored the strength of a shared combo | Fixed, with a test |
| Numbers in code instead of in the config | Moved to `AiMageConfig` |

## Numbers

- 38 tests pass.
- A player who combines with friends won every simulated fight in about two and a half minutes. A player who does nothing loses most of them.
- 275 to 305 frames per second with more than a hundred enemies on the development PC. Not tested on a weak PC.

## Next, in this order

1. Somebody plays it. Is finishing a friend's spell fun, and do friends help or get in the way?
2. Figures have only two steps and one casting pose. More frames are the largest gain in the art that is left.
3. Sound. There is none.
4. A test on a weaker PC and with a real controller.
