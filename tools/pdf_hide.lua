-- Pandoc filter for tools/make_pdf.sh: leaves out of the PDF the sections that only a
-- maintainer needs (the raw C bindings and the internal words of the gfx reference, in English
-- and in French). They stay in the Markdown files on GitHub.
local hidden = {
  "Raw C bindings", "Internal words", "Keys on the boards (internal)",
  "Liaisons C brutes", "Mots internes", "Touches sur les cartes (interne)",
}

local function is_hidden(text)
  for _, h in ipairs(hidden) do
    if text:sub(1, #h) == h then return true end
  end
  return false
end

function Pandoc(doc)
  local out = pandoc.List()
  local skipping = false
  for _, b in ipairs(doc.blocks) do
    if b.t == "Header" and b.level <= 3 then
      skipping = b.level == 3 and is_hidden(pandoc.utils.stringify(b.content))
    end
    if not skipping then out:insert(b) end
  end
  doc.blocks = out
  return doc
end
