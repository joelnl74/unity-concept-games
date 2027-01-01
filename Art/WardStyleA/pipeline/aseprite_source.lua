-- aseprite -b --script-param dir=<layer strips> --script-param out=<file.aseprite> --script aseprite_source.lua
local dir, out = app.params["dir"], app.params["out"]
local order = {"wand_behind","boots","robe","arms","wand","hat","cleanup"}
local clips = {{"idle",{140,140,140,140}},{"walk",{90,90,90,90,90,90}},{"cast",{60,80,120}}}
local spr = Sprite(64, 64, ColorMode.RGB); local total = 52
for i = 2, total do spr:newEmptyFrame(i) end
for n, name in ipairs(order) do
  local layer = n == 1 and spr.layers[1] or spr:newLayer(); layer.name = name
  local strip = Image{ fromFile = dir .. "/" .. name .. ".png" }
  for i = 1, total do
    local im = Image(64, 64, ColorMode.RGB); im:drawImage(strip, Point(-(i - 1) * 64, 0))
    if not im:isEmpty() then spr:newCel(layer, i, im, Point(0, 0)) end
  end
end
local f = 1
for _, c in ipairs(clips) do for _, d in ipairs({"S","E","N","W"}) do
  local tag = spr:newTag(f, f + #c[2] - 1); tag.name = c[1] .. "_" .. d
  for _, ms in ipairs(c[2]) do spr.frames[f].duration = ms / 1000; f = f + 1 end
end end
spr:saveAs(out)
