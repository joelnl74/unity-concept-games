# Repeatable art pass
## 1. Prepare
Work from the extracted root. Check PixelLab MCP tools, current schema and available credits, Aseprite executable or bridge and Python with Pillow. Use the connected generator or Aseprite directly. Do not assume a particular integration is installed. If PixelLab fails after submission, check the existing job before retrying. Without either art tool, prepare prompts and QA only. Do not claim generation.

Create work/<id>/r01/{raw,source,export,evidence}. Copy templates/REVIEW.md there. Preserve all originals. Log prompt, actual settings, reference names, job ID, seed if available and spend if known. Keep secrets out. Start with a single violet idle key pose, then a 4-frame idle. Defer other colours until the base reads at game scale. Reuse the approved pose as the rotation reference. Never generate four unrelated families.

## 2. Make and check
Use PIXELLAB.md. Inspect raw at 1× on a dark floor and at 6× nearest neighbour. Check the silhouette in grayscale. Clean in Aseprite or PixelLab editor. Fix outline gaps, isolated noise, stance and anatomy. Export one facing and clip per uniform untrimmed sheet and preserve editable source. For a four-frame horizontal character idle run

    python tools/check.py work/mage_violet/r01/export/idle_S.png 64 64 4 --idle

For a single still change 4 to 1. Use the actual cell sizes and count on other sheets. Omit --idle for other actions. Use --opaque for solid tiles and --soft for translucent FX. Save JSON output with the evidence. The tool checks raster properties only. Review any edge warnings and explain intentional ones. Verify the pivot separately in the editor.

## 3. Independent check
Launch a fresh art-reviewer subagent in its own context. Pass the paths to the rubric, brief, canonical scene, relevant sheet, candidate exports and true scale captures. Hide maker opinions, scores and preferred variant. Ask it to open images and return the structured report. If unavailable use a separate Claude session with the reviewer file. Mark pending independent review until it returns. Do not let the reviewer modify candidates.

## 4. Patch and double-check
Save changes to a new revision. Address the most important failed item first using a local edit. Regenerate only when geometry or angle makes repair inefficient. Preserve all passing details. Repeat the raster check, the 1× and 6× check, and compare at least two loops in motion for animations. Test in a packed room or mark scene evidence pending. Ask a fresh reviewer to score the revised version blind, then compare results. Even if the first pass looks clean, require a second inspection of the final export. Record no-change with evidence when appropriate. Do not introduce needless edits.

## 5. Reflect and stop
After each pass record the change, visible effect, remaining errors, scores and next single experiment. Default to three revision rounds per asset or the user's smaller budget. Keep the best valid revision. Stop on repeated regression or exhausted credits. At the cap return the best candidate and named blockers, never silently approve it. Published assets require the rubric gate. Promising key poses may advance as provisional studies while motion or scene tests remain open.
Update DECISIONS.md with evidence. Propose a versioned guide change only for repeated improvements across two assets. Preserve Style A and keep individual exceptions local.
