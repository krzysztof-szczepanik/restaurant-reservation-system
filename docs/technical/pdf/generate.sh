#!/usr/bin/env bash

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
TECHNICAL_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"

cd "$TECHNICAL_DIR"

# Check required tools.
for tool in pandoc xelatex; do
    if ! command -v "$tool" >/dev/null 2>&1; then
        echo "Error: $tool was not found."
        exit 1
    fi
done

# Locate Inkscape.
if [[ -z "${INKSCAPE:-}" ]]; then
    if command -v inkscape >/dev/null 2>&1; then
        INKSCAPE="$(command -v inkscape)"
    elif [[ -x "/d/Programy/Inkscape/bin/inkscape.exe" ]]; then
        INKSCAPE="/d/Programy/Inkscape/bin/inkscape.exe"
    else
        echo "Error: Inkscape was not found."
        exit 1
    fi
fi

# Create a temporary build directory.
BUILD_DIR="$(mktemp -d "$SCRIPT_DIR/.build.XXXXXX")"

trap 'rm -rf "$BUILD_DIR"' EXIT

# Convert SVG diagrams to vector PDF files.
for image in assets/pl/*.svg; do
    name="$(basename "$image" .svg)"

    echo "Converting $name.svg..."

    "$INKSCAPE" "$image" \
        --export-type=pdf \
        --export-filename="$(cygpath -m "$BUILD_DIR/$name.pdf")"
done

echo "Generating technical documentation..."

pandoc \
    pages/pl/mainpage.md \
    pages/pl/architecture.md \
    pages/pl/data-models.md \
    pages/pl/business-logic.md \
    pages/pl/database.md \
    pages/pl/testing.md \
    --from=markdown-citations-smart \
    --pdf-engine=xelatex \
    --include-in-header=pdf/template.tex \
    --lua-filter=pdf/doxygen-filter.lua \
    --resource-path="$(cygpath -m "$BUILD_DIR")" \
    --metadata=lang:pl-PL \
    --toc \
    --toc-depth=2 \
    --number-sections \
    -V papersize=a4 \
    -V geometry:margin=25mm \
    -V mainfont="Arial" \
    -V fontsize=11pt \
    -V colorlinks=true \
    -V linkcolor=PrimaryColor \
    -V urlcolor=PrimaryColor \
    -o "$BUILD_DIR/Technical_Documentation_Condensed_PL.pdf"

mv "$BUILD_DIR/Technical_Documentation_Condensed_PL.pdf" \
    Technical_Documentation_Condensed_PL.pdf

echo "Technical documentation generated successfully."