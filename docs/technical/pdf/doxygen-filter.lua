local documentation_url =
    "https://krzysztof-szczepanik.github.io/restaurant-reservation-system/pl/"

local pages = {
    architecture = "Architektura",
    data_models = "Modele danych",
    business_logic = "Logika biznesowa",
    database = "Baza danych",
    testing = "Testowanie"
}

-- Convert Doxygen references to hyperlinks.
local function create_reference(target, label)
    if pages[target] then
        return pandoc.Link(
            label or pages[target],
            "#" .. target
        )
    end

    local name = target:match("([^:]+)$") or target

    return pandoc.Link(
        {pandoc.Code(label or name)},
        documentation_url
    )
end

-- Convert Doxygen references.
function Inlines(elements)
    local result = pandoc.List()
    local i = 1

    while i <= #elements do
        local element = elements[i]

        if element.t == "Str"
            and element.text == "@ref"
            and elements[i + 2]
            and elements[i + 2].t == "Str" then

            local target = elements[i + 2].text
            local punctuation = target:match("([.,;:])$")

            if punctuation then
                target = target:sub(1, -2)
            end

            i = i + 3

            local label = nil

            if elements[i]
                and elements[i].t == "Space"
                and elements[i + 1]
                and elements[i + 1].t == "Str" then

                local value = elements[i + 1].text
                local quoted, suffix =
                    value:match('^"(.-)"(.*)$')

                if quoted then
                    label = quoted
                    punctuation = suffix
                    i = i + 2
                end
            end

            result:insert(create_reference(target, label))

            if punctuation and punctuation ~= "" then
                result:insert(pandoc.Str(punctuation))
            end

        elseif element.t == "Str"
            and element.text == "@note" then

            result:insert(
                pandoc.Strong({pandoc.Str("Uwaga:")})
            )

            i = i + 1

        else
            result:insert(element)
            i = i + 1
        end
    end

    return result
end

-- Convert Doxygen image directives.
function Para(element)
    local text = pandoc.utils.stringify(element)

    local filename, caption =
        text:match('^@image%s+html%s+(%S+)%s*"(.-)"')

    if not filename then
        filename = text:match("^@image%s+html%s+(%S+)")
        caption = ""
    end

    if filename then
        filename = filename:gsub("%.svg$", ".pdf")

        local image = pandoc.Image(caption, filename)
        image.attributes.width = "95%"

        return pandoc.Para({image})
    end
end

-- Convert documentation navigation to internal links.
function BulletList(element)
    local items = pandoc.List()

    for _, item in ipairs(element.content) do
        local text = pandoc.utils.stringify(item)

        local target, description =
            text:match("^@subpage%s+(%S+)%s*(.*)$")

        if target and pages[target] then
            local content = pandoc.List()

            content:insert(create_reference(target))

            if description ~= "" then
                content:insert(pandoc.Space())
                content:insert(pandoc.Str(description))
            end

            items:insert({
                pandoc.Plain(content)
            })
        else
            items:insert(item)
        end
    end

    return pandoc.BulletList(items)
end

-- Add a link to the complete online API reference.
function Pandoc(document)
    local blocks = pandoc.List()

    for _, block in ipairs(document.blocks) do
        local text = pandoc.utils.stringify(block)

        if block.t == "Para"
            and text:find("Wygenerowane indeksy", 1, true) then

            blocks:insert(pandoc.Para({
                pandoc.Str("Szczegółowa dokumentacja API jest dostępna w wersji internetowej:"),
                pandoc.Space(),
                pandoc.Link(
                    "Dokumentacja techniczna online",
                    documentation_url
                ),
                pandoc.Str(".")
            }))
        else
            blocks:insert(block)
        end
    end

    document.blocks = blocks

    return document
end