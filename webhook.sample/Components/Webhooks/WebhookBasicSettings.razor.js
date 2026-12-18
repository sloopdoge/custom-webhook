// Mirrors the path input in a layer that highlights {parameter} tokens.
// The layer is rendered on the client, so typed text never waits for a server round trip.
const parameterName = /^[A-Za-z_][A-Za-z0-9_]*$/;
const bound = new WeakSet();

export function highlightPath(field) {
    const input = field?.querySelector("input");
    const text = field?.querySelector(".path-highlight > span");
    if (!input || !text) return;
    const layer = text.parentElement;
    const syncScroll = () => {
        layer.scrollLeft = input.scrollLeft;
    };
    const render = () => {
        text.replaceChildren(...tokenize(input.value));
        syncScroll();
        requestAnimationFrame(syncScroll);
    };

    if (!bound.has(input)) {
        bound.add(input);
        input.addEventListener("input", render);
        for (const name of ["scroll", "keyup", "click", "select", "focus", "blur"])
            input.addEventListener(name, syncScroll);
        // The input text turns transparent only once the layer is live.
        field.classList.add("is-highlighted");
    }

    render();
}

function tokenize(value) {
    const nodes = [];
    let last = 0;
    for (const match of value.matchAll(/\{[^{}]*\}/g)) {
        if (match.index > last) nodes.push(document.createTextNode(value.slice(last, match.index)));
        const token = document.createElement("span");
        token.className = parameterName.test(match[0].slice(1, -1)) ? "path-param" : "path-param invalid";
        token.textContent = match[0];
        nodes.push(token);
        last = match.index + match[0].length;
    }

    if (last < value.length) nodes.push(document.createTextNode(value.slice(last)));
    return nodes;
}
