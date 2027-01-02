-- Copyright 2026 Luginfo10
-- https://luginf.github.io/lugforth/
--
-- Licensed under the Apache License, Version 2.0 (the "License");
-- you may not use this file except in compliance with the License.
-- You may obtain a copy of the License at
--
--     http://www.apache.org/licenses/LICENSE-2.0
--
-- Unless required by applicable law or agreed to in writing, software
-- distributed under the License is distributed on an "AS IS" BASIS,
-- WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
-- See the License for the specific language governing permissions and
-- limitations under the License.

-- Pandoc filter for tools/make_pdf.sh, after pdf_hide.lua and pdf_tables.lua: writes the cover, the contents, the list
-- of sections under each chapter title, the code with its colors, and the style of the tables. The commands it uses
-- are in tools/pdf_header.tex.
local function raw(s) return pandoc.RawBlock('latex', s) end
local function rawin(s) return pandoc.RawInline('latex', s) end
local function latex(inlines)
  return (pandoc.write(pandoc.Pandoc({ pandoc.Plain(inlines) }), 'latex'):gsub('%s+$', ''))
end
-- the label pandoc gives to a title: not its identifier when it has accents
local function label(h)
  local t = pandoc.write(pandoc.Pandoc({ pandoc.Header(2, {}, pandoc.Attr(h.identifier)) }), 'latex')
  return t:match('\\label{([^}]*)}') or h.identifier
end

-- Code: the name after a : in red, comments in gray, the prompt > in the accent color.
local special = { ['\\'] = '\\textbackslash{}', ['{'] = '\\{', ['}'] = '\\}' }
local function esc(s) return (s:gsub('[\\{}]', special)) end
local function paint(line)
  local out, code, comment = '', line, ''
  local at = line:find('^\\ ') or line:find(' \\ ', 1, true)
  if at then
    if line:sub(at, at) == ' ' then at = at + 1 end
    code, comment = line:sub(1, at - 1), line:sub(at)
  end
  if code:sub(1, 2) == '> ' then
    out, code = '\\fthprompt{>} ', code:sub(3)
  end
  local blank, name, rest = code:match('^(%s*): (%S+)(.*)$')
  if name then
    out, code = out .. blank .. ': \\fthname{' .. esc(name) .. '}', rest
  end
  out = out .. esc(code)
  if comment ~= '' then out = out .. '\\fthnote{' .. esc(comment) .. '}' end
  return out
end
function CodeBlock(b)
  local lines = {}
  for l in (b.text .. '\n'):gmatch('(.-)\n') do lines[#lines + 1] = paint(l) end
  -- a short one is not cut between two pages
  return raw('\\begin{codebox}' .. (#lines > 14 and '[breakable]' or '') .. '\n\\begin{forthcode}\n' .. table.concat(lines, '\n') .. '\n\\end{forthcode}\n\\end{codebox}')
end

-- Tables: small titles, the words of the first column in red, one row in two on a pale ground.
local function first(cell, text)
  local b = cell.contents[1]
  if b and (b.t == 'Plain' or b.t == 'Para') then b.content:insert(1, rawin(text)) end
end
function Table(t)
  for _, row in ipairs(t.head.rows) do
    for _, cell in ipairs(row.cells) do first(cell, '\\tablehead{}') end
  end
  for _, body in ipairs(t.bodies) do
    for i, row in ipairs(body.body) do
      local cell = row.cells[1]
      if cell then
        cell.contents = cell.contents:walk({ Code = function(c) return rawin('\\wordname{' .. latex({ c }) .. '}') end })
        if i % 2 == 0 then
          if #cell.contents == 0 then cell.contents = pandoc.Blocks({ pandoc.Plain({}) }) end
          first(cell, '\\rowcolor{zebra}')
        end
      end
    end
  end
  return t
end

-- French: the space before : ; ? ! » and after « does not break the line
local function french(inlines)
  for i = 2, #inlines do
    local a, b = inlines[i - 1], inlines[i]
    local gap = a.t == 'Space' or a.t == 'SoftBreak'
    if gap and b.t == 'Str' and (b.text:match('^[:;?!]') or b.text:sub(1, 2) == '»') then
      inlines[i - 1] = pandoc.Str('\u{a0}')
    elseif a.t == 'Str' and a.text:sub(-2) == '«' and (b.t == 'Space' or b.t == 'SoftBreak') then
      inlines[i] = pandoc.Str('\u{a0}')
    end
  end
  return inlines
end

function Pandoc(doc)
  if doc.meta['manual-lang'] and pandoc.utils.stringify(doc.meta['manual-lang']) == 'fr' then
    doc = doc:walk({ Inlines = french })
  end
  local function meta(k) return doc.meta[k] and pandoc.utils.stringify(doc.meta[k]) or '' end
  local fr = meta('manual-lang') == 'fr'
  local out, contents = pandoc.List(), pandoc.List()
  local sections, place      -- of the chapter being read, and where its list goes
  local function close()
    if place and #sections > 1 then
      out[place] = raw('\\begin{chaptersections}{' .. (fr and 'Dans ce chapitre' or 'In this chapter') .. '}\n'
        .. table.concat(sections, '\n') .. '\n\\end{chaptersections}')
    end
  end
  for _, b in ipairs(doc.blocks) do
    if b.t == 'Header' and (b.level == 2 or b.level == 3) then out:insert(raw('\\needspace{45mm}')) end
    if b.t == 'Header' and b.level == 1 then
      close()
      out:insert(b)
      out:insert(raw('% sections'))
      sections, place = {}, #out
      contents:insert('\\contentschapter{' .. label(b) .. '}{' .. latex(b.content) .. '}')
    elseif b.t == 'Header' and b.level == 2 then
      out:insert(b)
      local e = '\\contentsentry{' .. label(b) .. '}{' .. latex(b.content) .. '}'
      if sections then sections[#sections + 1] = e end
      contents:insert(e)
    elseif b.t == 'Para' and #b.content == 1 and b.content[1].t == 'Image' and b.content[1].src:find('lugforth_logo') then
      -- the logo at the top of some chapters: not under the bands
    else
      out:insert(b)
    end
  end
  close()
  out:insert(1, raw('\\manualcover{' .. (fr and 'Manuel' or 'Manual') .. '}{'
    .. (fr and 'un petit Forth, dans un seul programme' or 'a small Forth, in a single program') .. '}{'
    .. 'luginf.github.io/lugforth\\par ' .. meta('manual-date') .. '\\enspace /\\enspace Apache 2.0}'))
  out:insert(2, raw('\\chapter*{\\contentsname}\\markboth{\\protect\\hyperlink{manualcontents}{\\protect\\color{pale}\\contentsname}}{}\\hypertarget{manualcontents}{}\n'
    .. '\\setlength{\\columnsep}{10mm}\\begin{multicols}{2}\n' .. table.concat(contents, '\n') .. '\n\\end{multicols}'))
  doc.blocks = out
  return doc
end
