document.addEventListener("DOMContentLoaded", () => carouselCardsManager.init());

const carouselCardsManager = {
    cache: {},
    headerType: "image",
    cardIndex: 1,
    maxCards: 10,

    init() {
        this.cacheDOM();
        this.bindEvents();
        this.syncHeaderType();
    },

    cacheDOM() {
        [
            "cardsContainer", "addCardBtn", "carouselTabs",
            "card1", "bodyTextCard1", "BodyVariableCarousel1", "bodyVariableCard1"
        ].forEach(id => this.cache[id] = document.getElementById(id));

        this.cache.firstHeaderType = document.querySelector("#card1 .header-type");
        const firstAddVar = document.querySelector("#card1 .variable-button");
        firstAddVar?.addEventListener("click", () => this.addBodyVariableCard(1));
    },

    bindEvents() {
        this.cache.firstHeaderType?.addEventListener("click", e => this.changeHeaderType(e));
        this.cache.addCardBtn?.addEventListener("click", () => this.addCard());
        this.cache.cardsContainer?.addEventListener("change", e => this.handleFileUpload(e));

        // text + variable handler for card1
        this.bindBodyTextEvents(1);

        // counter
        this.cache.cardsContainer?.addEventListener("input", e => {
            if (e.target.classList.contains("msg-text")) {
                const counter = e.target.closest(".form-group")?.querySelector(".msg-count");
                if (counter) counter.textContent = `${e.target.value.length}/160`;
            }
        });
    },

    bindBodyTextEvents(cardIndex) {
        debugger;
        const t = document.getElementById(`bodyTextCard${cardIndex}`);
        t?.addEventListener("input", () => this.handleBodyInput(cardIndex));
    },

    changeHeaderType(e) {
        const btn = e.target.closest("button[data-type]");
        if (btn) {
            this.headerType = btn.dataset.type;
            this.syncHeaderType();
        }
    },

    addCard() {
        if (this.cardIndex >= this.maxCards) return alert("Maximum 10 cards allowed!");
        this.cardIndex++;

        // add tab
        this.cache.addCardBtn.parentNode.before(
            Object.assign(document.createElement("li"), {
                className: "nav-item",
                innerHTML: `<button class="nav-link" data-bs-toggle="tab" data-bs-target="#card${this.cardIndex}">Card ${this.cardIndex}</button>`
            })
        );

        const newCard = this.cloneCard();
        this.resetCard(newCard, this.cardIndex);
        this.cache.cardsContainer.appendChild(newCard);

        this.bindBodyTextEvents(this.cardIndex);
        this.syncHeaderType();
    },

    cloneCard() {
        const firstCard = document.querySelector(".card-pane");
        return firstCard.cloneNode(true);
    },

    resetCard(card, index) {
        card.id = `card${index}`;
        card.dataset.index = index;
        card.classList.remove("show", "active");

        // reset previews
        card.querySelectorAll(".preview-img, .preview-video").forEach(p => {
            p.classList.add("d-none");
            p.removeAttribute("src");
            p.load?.();
        });

        // reset inputs
        card.querySelectorAll(".file-input, .msg-text").forEach(el => el.value = "");
        card.querySelector(".msg-count").textContent = "0/160";

        // update IDs
        card.querySelector(".msg-text").id = `bodyTextCard${index}`;
        card.querySelector("[id^='BodyVariableCarousel']").id = `BodyVariableCarousel${index}`;
        card.querySelector("[id^='bodyVariableCard']").id = `bodyVariableCard${index}`;

        // update Add Variable button
        const addVarBtn = card.querySelector(".variable-button");
        if (addVarBtn) addVarBtn.setAttribute("onclick", `carouselCardsManager.addBodyVariableCard(${index})`);
    },

    syncHeaderType() {
        document.querySelectorAll(".card-pane").forEach(card => {
            const fileInput = card.querySelector(".file-input");
            const img = card.querySelector(".preview-img");
            const vid = card.querySelector(".preview-video");

            card.querySelectorAll(".header-type button")
                .forEach(btn => btn.classList.toggle("active", btn.dataset.type === this.headerType));

            if (fileInput) {
                fileInput.accept = this.headerType === "image" ? "image/*" : "video/*";
                img?.classList.add("d-none");
                vid?.classList.add("d-none");
            }
        });
    },

    handleFileUpload(e) {
        if (!e.target.classList.contains("file-input")) return;
        const file = e.target.files[0]; if (!file) return;

        const card = e.target.closest(".card-content");
        const isImg = this.headerType === "image";
        const preview = card.querySelector(isImg ? ".preview-img" : ".preview-video");
        if (!preview) return;

        const reader = new FileReader();
        reader.onload = ev => {
            preview.src = ev.target.result;
            preview.classList.remove("d-none");
        };
        reader.readAsDataURL(file);
    },

    handleBodyInput(cardIndex) {
        debugger;
        const t = document.getElementById(`bodyTextCard${cardIndex}`);
        if (!t) return;

        if (t.value.endsWith("{{")) {
            const used = this.getUsedVars(t.value);
            const next = used.length ? Math.max(...used) + 1 : 1;
            t.value = t.value.slice(0, -2) + `{{${next}}}`;
            t.setSelectionRange(t.value.length, t.value.length);
        }
        this.toggleBodyVariableSample(cardIndex);
        this.validateBodySamples(cardIndex);
    },

    addBodyVariableCard(cardIndex) {
        debugger;
        const t = document.getElementById(`bodyTextCard${cardIndex}`);
        if (!t) return;
        const used = this.getUsedVars(t.value);
        const next = used.length ? Math.max(...used) + 1 : 1;
        t.value += (t.value && !t.value.endsWith(" ") ? " " : "") + `{{${next}}}`;
        t.dispatchEvent(new Event("input"));
    },

    toggleBodyVariableSample(cardIndex) {
        debugger;
        const t = document.getElementById(`bodyTextCard${cardIndex}`);

        const wrap = document.getElementById(`BodyVariableCarousel${cardIndex}`)
            || (cardIndex === 1 ? document.getElementById("BodyVariableCarousel") : null);

        const c = document.getElementById(`bodyVariableCard${cardIndex}`)
            || (cardIndex === 1 ? document.getElementById("bodyVariableCard") : null);

        if (!t || !wrap || !c) return;

        const unique = [...new Set(this.getUsedVars(t.value))].sort((a, b) => a - b);
        wrap.style.display = unique.length ? "block" : "none";

        // remove old
        [...c.children].forEach(child => {
            const i = +child.querySelector("input[data-var-index]")?.dataset.varIndex;
            if (!unique.includes(i)) child.remove();
        });

        // add missing
        unique.forEach(i => {
            const id = `sampleBodyVar${cardIndex}_${i}`;
            if (!document.getElementById(id)) {
                c.insertAdjacentHTML("beforeend", this.variableInputTemplate(cardIndex, i, id));
                c.querySelector(`#${id}`).addEventListener("input", () => this.validateBodySamples(cardIndex));
            }
        });
    },

    variableInputTemplate(cardIndex, i, id) {
        return `
        <div class="d-flex align-items-center gap-2 mb-2">
            <input type="text" class="form-control form-control-sm w-auto" value="{{${i}}}" readonly disabled style="width: 100px;" />
            <div class="flex-grow-1 position-relative">
                <input type="text" class="form-control form-control-sm" id="${id}" data-var-index="${i}" placeholder="Enter content for {{${i}}}" />
            </div>
        </div>
    `;
    },

    validateBodySamples(cardIndex) {
        const c = document.getElementById(`bodyVariableCard${cardIndex}`)
            || (cardIndex === 1 ? document.getElementById("bodyVariableCard") : null);

        if (!c) return;

        c.querySelectorAll("input[placeholder^='Enter content for']").forEach(input => {
            const wrap = input.closest(".position-relative"),
                error = wrap?.querySelector(".invalid-feedback"),
                empty = input.value.trim() === "";

            input.classList.toggle("is-invalid", empty);

            if (empty && !error) {
                wrap.appendChild(Object.assign(document.createElement("div"), {
                    className: "invalid-feedback",
                    innerText: "Add sample text"
                }));
            } else if (!empty) {
                error?.remove();
            }
        });
    },

    getUsedVars(text) {
        return [...text.matchAll(/\{\{(\d+)\}\}/g)].map(m => +m[1]);
    }
};
