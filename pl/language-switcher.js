document.addEventListener("DOMContentLoaded", () => {
    const isPolish = document.documentElement.lang === "pl";
    const projectBrief = document.getElementById("projectbrief");

    if (!projectBrief) {
        return;
    }

    const switcher = document.createElement("div");
    switcher.id = "language-switcher";

    const languages = [
        { label: "EN", href: isPolish ? "../index.html" : "index.html", active: !isPolish },
        { label: "PL", href: isPolish ? "index.html" : "pl/index.html", active: isPolish }
    ];

    languages.forEach((language, index) => {
        if (index > 0) {
            const separator = document.createElement("span");
            separator.textContent = "|";
            switcher.appendChild(separator);
        }

        const link = document.createElement("a");
        link.textContent = language.label;
        link.href = language.href;

        if (language.active) {
            link.classList.add("active");
            link.setAttribute("aria-current", "true");
        }

        switcher.appendChild(link);
    });

    document.body.appendChild(switcher);
});
