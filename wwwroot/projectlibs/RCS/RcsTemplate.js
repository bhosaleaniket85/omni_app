function redirectToTemplate() {
    window.location.href = "/RCSMessage/RCSTemplate/AddEditTemplate";
}


const mediaSizeDropdown = document.getElementById("MediaSize");
const templateTypeDropdown = document.getElementById("TemplateType");

const mediaSizeOptions = {
    "1": [ // Rich Card
        { value: "1", text: "Medium" },
        { value: "2", text: "Short" },
        { value: "3", text: "Tall" }
    ],
    "2": [ // Carousel
        { value: "1", text: "Medium" },
        { value: "2", text: "Short" }
    ],
    "3": [] // Text Message (or others)
};

function updateMediaSizeOptions() {
    const selectedTemplateType = templateTypeDropdown.value;
    const options = mediaSizeOptions[selectedTemplateType] || [];

    // Clear existing options
    mediaSizeDropdown.innerHTML = '<option value="">Select Media Size</option>';

    let defaultSelected = false;

    // Add filtered options
    options.forEach(opt => {
        const option = document.createElement("option");
        option.value = opt.value;
        option.textContent = opt.text;
        // Make "Medium" (value: "1") selected by default
        if (!defaultSelected && opt.value === "1") {
            option.selected = true;
            defaultSelected = true;
        }
        mediaSizeDropdown.appendChild(option);
    });
}

templateTypeDropdown.addEventListener("change", updateMediaSizeOptions);

// Run on page load to reflect initial selection
document.addEventListener("DOMContentLoaded", updateMediaSizeOptions);

// Template name validations
document.addEventListener("DOMContentLoaded", function () {
    const input = document.getElementById("TemplateName");
    const errorSpan = document.getElementById("templateNameError");
    const counter = document.getElementById("templateNamecount");

    input.addEventListener("input", function () {
        // Replace spaces with underscores automatically
        const originalValue = input.value;
        const updatedValue = originalValue.replace(/\s+/g, '_');

        if (originalValue !== updatedValue) {
            input.value = updatedValue;
        }

        const value = input.value.trim();
        counter.textContent = `${value.length}/40`;

        // Local validation
        if (value.length < 2) {
            errorSpan.textContent = "Minimum 2 characters required.";
            return;
        } else if (!/^[A-Za-z0-9_]+$/.test(value)) {
            errorSpan.textContent = "Only letters, numbers, and underscore (_) allowed. No special characters.";
            return;
        } else if (/^\d+$/.test(value)) {
            errorSpan.textContent = "Only numbers are not allowed.";
            return;
        }

        // Remote validation (check if name exists)
        fetch(`/RCSMessage/RCSTemplate/CheckNameExists?name=${encodeURIComponent(value)}`)
            .then(response => response.json())
            .then(data => {
                if (data.exists) {
                    errorSpan.textContent = "Template name already exists.";
                } else {
                    errorSpan.textContent = "";
                }
            })
            .catch(error => {
                console.error("Error checking template name:", error);
                errorSpan.textContent = "Error checking template name.";
            });
    });
});

//click event for template type
document.addEventListener("DOMContentLoaded", function () {
    const templateType = document.getElementById("TemplateType");
    const cardOrientation = document.getElementById("CardOrientation").closest(".mb-3");
    const mediaSize = document.getElementById("MediaSize").closest(".mb-3");
    const mediaUpload = document.getElementById("MediaUploadInput").closest(".col-md-6");
    const addCardBtn = document.getElementById("addCardBtn");
    const mainCard = document.getElementById("mainCard").closest(".page-container");
    const cardTitleSection = document.getElementById("textcard").closest(".col-md-12");
    const cardDescriptionSection = document.getElementById("CardDescription").closest(".col-md-12");
    const suggestionContainer = document.getElementById("suggestionContainer").closest(".container");
    const textMessageField = document.getElementById("textMessageField");
    const cardAlignmentDiv = document.getElementById("CardAlignment").closest(".mb-3");

    let lastValue = templateType.value; // 🔹 Track last selected value

    function toggleFields() {
            if (templateType.value === "1") { // Rich Card
                cardOrientation.style.display = "block";
                mediaSize.style.display = "block";
                mediaUpload.style.display = "block";
                cardTitleSection.style.display = "block";
                cardDescriptionSection.style.display = "block";
                addCardBtn.style.display = "none";
                mainCard.style.display = "none";
                suggestionContainer.style.display = "block";
                textMessageField.style.display = "none";
            } else if (templateType.value === "2") { // Carousel
                cardOrientation.style.display = "none";
                mediaSize.style.display = "block";
                mediaUpload.style.display = "none";
                addCardBtn.style.display = "block";
                mainCard.style.display = "block";
                cardTitleSection.style.display = "none";
                cardDescriptionSection.style.display = "none";
                suggestionContainer.style.display = "none";
                textMessageField.style.display = "none";

                cardAlignmentDiv.style.display = "none"; // ✅ Ensure CardAlignment is hidden
            } else if (templateType.value === "3") { // Text Message
                cardOrientation.style.display = "none";
                mediaSize.style.display = "none";
                mediaUpload.style.display = "none";
                addCardBtn.style.display = "none";
                mainCard.style.display = "none";
                cardTitleSection.style.display = "none";
                cardDescriptionSection.style.display = "none";
                suggestionContainer.style.display = "block";
                textMessageField.style.display = "block";

                cardAlignmentDiv.style.display = "none"; // ✅ Also hide in this case
            } else {
                cardOrientation.style.display = "none";
                mediaSize.style.display = "none";
                mediaUpload.style.display = "none";
                addCardBtn.style.display = "none";
                mainCard.style.display = "none";
                suggestionContainer.style.display = "none";
                textMessageField.style.display = "none";

                cardAlignmentDiv.style.display = "none"; // ✅ Fallback hide
            }
        }

    templateType.addEventListener("change", function () {
        let confirmed = confirm("Are you sure you want to change the template type?");
        if (confirmed) {
            toggleFields();
            lastValue = templateType.value; // ✅ update last selected value
        } else {
            templateType.value = lastValue; // ✅ revert selection
            toggleFields(); // ✅ refresh UI after revert
        }
    });

    toggleFields(); // Initialize on page load
});



//document.addEventListener("DOMContentLoaded", function () {
//    const templateType = document.getElementById("TemplateType");
//    const cardOrientation = document.getElementById("CardOrientation").closest(".mb-3");
//    const mediaSize = document.getElementById("MediaSize").closest(".mb-3");
//    const mediaUpload = document.getElementById("MediaUploadInput").closest(".col-md-6");
//    const addCardBtn = document.getElementById("addCardBtn");
//    const mainCard = document.getElementById("mainCard").closest(".page-container");
//    const cardTitleSection = document.getElementById("textcard").closest(".col-md-12");
//    const cardDescriptionSection = document.getElementById("CardDescription").closest(".col-md-12");
//    const suggestionContainer = document.getElementById("suggestionContainer").closest(".container");
//    const textMessageField = document.getElementById("textMessageField");

//    const cardAlignmentDiv = document.getElementById("CardAlignment").closest(".mb-3"); // NEW LINE

//    function toggleFields() {
//        if (templateType.value === "1") { // Rich Card
//            cardOrientation.style.display = "block";
//            mediaSize.style.display = "block";
//            mediaUpload.style.display = "block";
//            cardTitleSection.style.display = "block";
//            cardDescriptionSection.style.display = "block";
//            addCardBtn.style.display = "none";
//            mainCard.style.display = "none";
//            suggestionContainer.style.display = "block";
//            textMessageField.style.display = "none";
//        } else if (templateType.value === "2") { // Carousel
//            cardOrientation.style.display = "none";
//            mediaSize.style.display = "block";
//            mediaUpload.style.display = "none";
//            addCardBtn.style.display = "block";
//            mainCard.style.display = "block";
//            cardTitleSection.style.display = "none";
//            cardDescriptionSection.style.display = "none";
//            suggestionContainer.style.display = "none";
//            textMessageField.style.display = "none";

//            cardAlignmentDiv.style.display = "none"; // ✅ Ensure CardAlignment is hidden
//        } else if (templateType.value === "3") { // Text Message
//            cardOrientation.style.display = "none";
//            mediaSize.style.display = "none";
//            mediaUpload.style.display = "none";
//            addCardBtn.style.display = "none";
//            mainCard.style.display = "none";
//            cardTitleSection.style.display = "none";
//            cardDescriptionSection.style.display = "none";
//            suggestionContainer.style.display = "block";
//            textMessageField.style.display = "block";

//            cardAlignmentDiv.style.display = "none"; // ✅ Also hide in this case
//        } else {
//            cardOrientation.style.display = "none";
//            mediaSize.style.display = "none";
//            mediaUpload.style.display = "none";
//            addCardBtn.style.display = "none";
//            mainCard.style.display = "none";
//            suggestionContainer.style.display = "none";
//            textMessageField.style.display = "none";

//            cardAlignmentDiv.style.display = "none"; // ✅ Fallback hide
//        }
//    }

//    templateType.addEventListener("change", toggleFields);
//    toggleFields(); // Initialize on page load
//});

//click event for Card Orientation
document.addEventListener("DOMContentLoaded", function () {
    const cardOrientation = document.getElementById("CardOrientation");
    const mediaSizeDiv = document.getElementById("MediaSize").closest(".mb-3");
    const cardAlignmentDiv = document.getElementById("CardAlignment").closest(".mb-3");

    function toggleFields() {
        if (cardOrientation.value === "1") {
            mediaSizeDiv.style.display = "block";
            cardAlignmentDiv.style.display = "none";
        } else if (cardOrientation.value === "2") {
            mediaSizeDiv.style.display = "none";
            cardAlignmentDiv.style.display = "block";
        }
    }

    // Hide CardAlignment initially
    cardAlignmentDiv.style.display = "none";
    mediaSizeDiv.style.display = "block";

    cardOrientation.addEventListener("change", toggleFields);
    toggleFields(); // Initialize on page load
});

//suggestionForms hide and show
document.addEventListener("DOMContentLoaded", function () {
    const addSuggestionBtn = document.getElementById("addSuggestion");
    const suggestionContainer = document.getElementById("suggestionContainer");
    const noActionsText = document.getElementById("noActions");
    const cancelSuggestionBtn = document.getElementById("cancelSuggestion");

    let suggestionCount = 0;
    const maxSuggestions = 3;
    let uniqueId = 0;

    function addSuggestionForm(suggestionData = null) {
        if (suggestionCount < maxSuggestions) {
            suggestionCount++;
            uniqueId++;
            noActionsText.classList.add("d-none");

            const newSuggestion = document.createElement("div");
            newSuggestion.className = "position-relative suggestion-form border rounded p-3 mt-2 m-3";
            newSuggestion.id = `suggestion-${uniqueId}`;
            newSuggestion.setAttribute("data-id", uniqueId);
            newSuggestion.innerHTML = `
                <button type="button" class="btn btn-sm btn-outline-danger position-absolute top-0 end-0 deleteSuggestion" data-id="${uniqueId}">
                    <i class="fa fa-trash-can"></i>
                </button>
                <div class="row mb-3 d-flex align-items-center gap-3">
                    <div class="d-flex gap-3 flex-grow-1 align-items-start">
                        <div class="col-md-3">
                            <label class="form-label d-block text-start">Type of Action</label>
                            <select class="form-control form-select actionSelect" id="actionSelect-${uniqueId}">
                                <option value="" selected disabled>Select Action</option>
                                <option value="Reply">Reply</option>
                                <option value="OpenUrl">URL Action</option>
                                <option value="Dial">Dialer Action</option>
                            </select>
                        </div>

                        <div class="d-flex gap-3 flex-grow-1 actionContent">
                            <div class="replyDiv action-div d-none d-flex gap-3">
                                <div class="col-md-6">
                                    <span class="text-muted float-end" id="replyCount-${uniqueId}">0/25</span>
                                    <label class="form-label d-block text-start">Suggestion Text</label>
                                    <input class="form-control" id="replyText-${uniqueId}" placeholder="Enter Display Text (${uniqueId})" type="text" maxlength="25" />
                                </div>
                                <div class="col-md-5">
                                    <label class="form-label d-block text-start">Suggestion Postback</label>
                                    <input class="form-control" id="replyPostback-${uniqueId}" placeholder="MESSAGED (${uniqueId})" type="text" readonly />
                                </div>
                            </div>

                            <div class="urlDiv action-div d-none d-flex gap-3">
                                <div class="col-md-3">
                                    <span class="text-muted float-end">0/25</span>
                                    <label class="form-label d-block text-start">Suggestion Text</label>
                                    <input class="form-control" id="urlText-${uniqueId}" placeholder="Enter Display Text (${uniqueId})" type="text" maxlength="25" />
                                </div>
                                <div class="col-md-4">
                                    <label class="form-label d-block text-start">Suggestion Postback</label>
                                    <input class="form-control" id="urlPostback-${uniqueId}" placeholder="VISITED (${uniqueId})" type="text" readonly />
                                </div>
                                <div class="col-md-4">
                                    <span class="text-muted float-end">0/2048</span>
                                    <label class="form-label d-block text-start">Enter URL</label>
                                    <input type="text" class="form-control" id="urlInput-${uniqueId}" placeholder="Enter URL (${uniqueId})">
                                </div>
                            </div>

                            <div class="dialerDiv action-div d-none d-flex gap-3">
                                <div class="col-md-3">
                                    <span class="text-muted float-end">0/25</span>
                                    <label class="form-label d-block text-start">Suggestion Text</label>
                                    <input class="form-control" id="dialerText-${uniqueId}" placeholder="Enter Display Text (${uniqueId})" type="text" maxlength="25" />
                                </div>
                                <div class="col-md-4">
                                    <label class="form-label d-block text-start">Suggestion Postback</label>
                                    <input class="form-control" id="dialerPostback-${uniqueId}" placeholder="CALLED (${uniqueId})" type="text" readonly />
                                </div>
                                <div class="col-md-4">
                                    <label class="form-label d-block text-start">Phone Number</label>
                                    <input type="tel" id="phone-${uniqueId}" class="form-control phone-input" placeholder="Enter phone number (${uniqueId})">
                                </div>
                            </div>
                        </div>
                    </div> 
                </div>
            `;

            suggestionContainer.appendChild(newSuggestion);

            // Reply counter
            const replyTextInput = newSuggestion.querySelector(`#replyText-${uniqueId}`);
            const replyTextCounter = newSuggestion.querySelector(`#replyCount-${uniqueId}`);
            replyTextInput.addEventListener("input", function () {
                if (replyTextInput.value.length > 25) {
                    replyTextInput.value = replyTextInput.value.substring(0, 25);
                }
                replyTextCounter.textContent = `${replyTextInput.value.length}/25`;
            });

            // URL Display Text counter
            const urlTextInput = newSuggestion.querySelector(`#urlText-${uniqueId}`);
            const urlTextCounter = newSuggestion.querySelector(`#urlText-${uniqueId}`)?.parentElement.querySelector("span.text-muted");
            if (urlTextInput && urlTextCounter) {
                urlTextInput.addEventListener("input", function () {
                    if (urlTextInput.value.length > 25) {
                        urlTextInput.value = urlTextInput.value.substring(0, 25);
                    }
                    urlTextCounter.textContent = `${urlTextInput.value.length}/25`;
                });
            }

            // Dialer Display Text counter
            const dialerTextInput = newSuggestion.querySelector(`#dialerText-${uniqueId}`);
            const dialerTextCounter = newSuggestion.querySelector(`#dialerText-${uniqueId}`)?.parentElement.querySelector("span.text-muted");
            if (dialerTextInput && dialerTextCounter) {
                dialerTextInput.addEventListener("input", function () {
                    if (dialerTextInput.value.length > 25) {
                        dialerTextInput.value = dialerTextInput.value.substring(0, 25);
                    }
                    dialerTextCounter.textContent = `${dialerTextInput.value.length}/25`;
                });
            }

            // URL Field: character limit + validation
            const urlInput = newSuggestion.querySelector(`#urlInput-${uniqueId}`);
            const urlCounter = urlInput?.parentElement.querySelector("span.text-muted");
            const urlError = document.createElement("div");
            urlError.className = "text-danger small mt-1";
            urlInput.parentElement.appendChild(urlError);
            function cleanURLInput(value) {
                return value.trim();
            }

            function isValidURLFormat(value) {
                return /^(https?:\/\/)[^\s$.?#].[^\s]*$/.test(value);
            }

            urlInput.addEventListener("input", () => {
                let cleanedValue = cleanURLInput(urlInput.value);

                if (cleanedValue.length > 2048) {
                    cleanedValue = cleanedValue.substring(0, 2048);
                }

                urlInput.value = cleanedValue;

                if (urlCounter) {
                    urlCounter.textContent = `${cleanedValue.length}/2048`;
                }

                const isValid = isValidURLFormat(cleanedValue);
                if (isValid || cleanedValue === "") {
                    urlError.textContent = "";
                    urlInput.classList.remove("is-invalid");
                }
            });

            urlInput.addEventListener("blur", () => {
                const urlValue = cleanURLInput(urlInput.value);
                urlInput.value = urlValue; // update cleaned value back in input

                const isValid = isValidURLFormat(urlValue);

                if (urlValue !== "" && !isValid) {
                    urlError.textContent = "Please enter a valid URL starting with http:// or https://";
                    urlInput.classList.add("is-invalid");
                } else {
                    urlError.textContent = "";
                    urlInput.classList.remove("is-invalid");
                }
            });

            initializePhoneInput(uniqueId);

            const actionSelect = newSuggestion.querySelector(".actionSelect");
            actionSelect.addEventListener("change", function (event) {
                const container = event.target.closest(".suggestion-form");
                const id = container.getAttribute("data-id");
                toggleDivs(container, id, actionSelect.value);
            });

            if (suggestionData) {
                const actionType = suggestionData.actionType;
                actionSelect.value = actionType;
                toggleDivs(newSuggestion, uniqueId, actionType);

                if (actionType === "Reply") {
                    replyTextInput.value = suggestionData.text || "";
                    replyTextInput.dispatchEvent(new Event("input"));
                    newSuggestion.querySelector(`#replyPostback-${uniqueId}`).value = suggestionData.postback || "";
                } else if (actionType === "OpenUrl") {
                    newSuggestion.querySelector(`#urlText-${uniqueId}`).value = suggestionData.text || "";
                    newSuggestion.querySelector(`#urlPostback-${uniqueId}`).value = suggestionData.postback || "";
                    newSuggestion.querySelector(`#urlInput-${uniqueId}`).value = suggestionData.url || "";
                    urlInput.dispatchEvent(new Event("input")); // update counter
                } else if (actionType === "Dial") {
                    newSuggestion.querySelector(`#dialerText-${uniqueId}`).value = suggestionData.text || "";
                    newSuggestion.querySelector(`#dialerPostback-${uniqueId}`).value = suggestionData.postback || "";
                    setTimeout(() => {
                        const phoneInput = newSuggestion.querySelector(`#phone-${uniqueId}`);
                        if (phoneInput && suggestionData.phone) {
                            phoneInput.value = suggestionData.phone;
                        }
                    }, 200);
                }
            }

            return newSuggestion;
        } else {
            alert("You can add only up to 3 suggestions.");
            return null;
        }
    }
    function initializePhoneInput(id) {
        setTimeout(() => {
            let phoneInput = document.querySelector(`#phone-${id}`);
            if (phoneInput) {
                let iti = window.intlTelInput(phoneInput, {
                    initialCountry: "in",
                    preferredCountries: ["us", "gb", "in"],
                    separateDialCode: false,
                    utilsScript: "https://cdnjs.cloudflare.com/ajax/libs/intl-tel-input/17.0.8/js/utils.js"
                });

                let flagContainer = phoneInput.parentElement.querySelector('.iti__flag-container');
                if (flagContainer) {
                    phoneInput.style.paddingLeft = "50px";
                    let flagButton = document.createElement("button");
                    flagButton.setAttribute("type", "button");
                    flagButton.classList.add("btn", "btn-outline-secondary", "border-0", "position-absolute", "start-0");
                    flagButton.style.height = "100%";
                    flagButton.style.width = "40px";
                    flagButton.style.background = "transparent";

                    flagButton.addEventListener("click", () => {
                        flagContainer.click();
                    });

                    phoneInput.parentElement.prepend(flagButton);
                }

                // Set initial dial code without space
                let initialCountryData = iti.getSelectedCountryData();
                phoneInput.value = `+${initialCountryData.dialCode}`;

                // Handle country change
                phoneInput.addEventListener("countrychange", function () {
                    let countryData = iti.getSelectedCountryData();
                    phoneInput.value = `+${countryData.dialCode}`;
                });

                // Prevent space being typed directly after country code
                phoneInput.addEventListener("input", function () {
                    // Remove all spaces from input
                    phoneInput.value = phoneInput.value.replace(/\s+/g, "");
                });
            }
        }, 100);
    }

    addSuggestionBtn.addEventListener("click", function () {
        addSuggestionForm();
    });

    suggestionContainer.addEventListener("click", function (event) {
        const deleteBtn = event.target.closest(".deleteSuggestion");
        if (deleteBtn) {
            const suggestionToRemove = deleteBtn.closest(".suggestion-form");
            if (suggestionToRemove) {
                suggestionToRemove.remove();
                suggestionCount--;
            }
            if (suggestionCount === 0) {
                noActionsText.classList.remove("d-none");
            }
        }
    });

    cancelSuggestionBtn.addEventListener("click", function () {
        document.querySelectorAll(".suggestion-form").forEach(el => el.remove());
        suggestionCount = 0;
        noActionsText.classList.remove("d-none");
    });

    function toggleDivs(container, id, selectedValue) {
        const actionContent = container.querySelector(".actionContent");
        const replyDiv = container.querySelector(".replyDiv");
        const urlDiv = container.querySelector(".urlDiv");
        const dialerDiv = container.querySelector(".dialerDiv");

        actionContent.classList.remove("d-none");
        replyDiv.classList.add("d-none");
        urlDiv.classList.add("d-none");
        dialerDiv.classList.add("d-none");

        if (selectedValue === "Reply") {
            replyDiv.classList.remove("d-none");
        } else if (selectedValue === "OpenUrl") {
            urlDiv.classList.remove("d-none");
        } else if (selectedValue === "Dial") {
            dialerDiv.classList.remove("d-none");
        }
    }
    function loadExistingSuggestions() {
        if (window.templateModel && window.templateModel.component) {
            try {
                let componentData = typeof window.templateModel.component === 'string'
                    ? JSON.parse(window.templateModel.component)
                    : window.templateModel.component;

                // Clear existing suggestion forms
                document.querySelectorAll(".suggestion-form").forEach(el => el.remove());
                suggestionCount = 0;

                // 👉 For templateType "1": suggestions are inside cards[0]
                if (componentData.templateType === "1" &&
                    Array.isArray(componentData.cards) &&
                    componentData.cards.length > 0) {

                    const firstCard = componentData.cards[0];
                    if (Array.isArray(firstCard.suggestions) && firstCard.suggestions.length > 0) {
                        firstCard.suggestions.forEach(suggestion => {
                            addSuggestionForm(suggestion);
                        });
                    }
                }

                // 👉 For templateType "3": suggestions are at the root level
                else if (componentData.templateType === "3" &&
                    Array.isArray(componentData.suggestions) &&
                    componentData.suggestions.length > 0) {

                    componentData.suggestions.forEach(suggestion => {
                        addSuggestionForm(suggestion);
                    });
                }

            } catch (error) {
                console.error("Error loading suggestions:", error);
            }
        }
    }
    loadExistingSuggestions();
});

//character length set for template name
document.addEventListener("DOMContentLoaded", function () {
    // Template Name Elements
    let templateNameInput = document.getElementById("TemplateName");
    let templateNameCharCount = document.getElementById("templateNamecount");
    let maxTemplateNameLength = 40;

    // Function to update character count and prevent exceeding max length
    function updateCharCount(input, counter, maxLength) {
        input.addEventListener("input", function () {
            if (this.value.length > maxLength) {
                this.value = this.value.substring(0, maxLength); // Trim excess characters
            }
            counter.textContent = `${this.value.length}/${maxLength}`;
        });
    }

    // Apply character counter and restriction to all fields
    updateCharCount(templateNameInput, templateNameCharCount, maxTemplateNameLength);
});

//card title add var 
document.addEventListener("DOMContentLoaded", function () {
    let titleTextarea = document.getElementById("textcard");
    let titleCharCount = document.getElementById("charCount");
    let maxTitleLength = 120;
    let titleContainer = titleTextarea.closest(".col-md-12");
    let usedVariables = new Set();
    let variableValues = new Map();
    let removedVariables = [];

    function updateCharCount() {
        titleCharCount.textContent = `${titleTextarea.value.length}/${maxTitleLength}`;
    }
    function getNextVariableNumber() {
        // Do not reuse removed numbers — just find the next highest number
        let allUsed = new Set([
            ...Array.from(usedVariables),
            ...Array.from(variableValues.keys())
        ]);
        let max = allUsed.size > 0 ? Math.max(...allUsed) : 0;
        return max + 1;
    }
    function addVariable(textarea, counter, maxLength) {
        let cursorPos = textarea.selectionStart;
        let textBefore = textarea.value.substring(0, cursorPos);
        let textAfter = textarea.value.substring(cursorPos);
        let variableNumber = getNextVariableNumber();
        let variable = `{{${variableNumber}}}`;

        if (textarea.value.length + variable.length <= maxLength) {
            textarea.value = textBefore + variable + textAfter;
            textarea.focus();
            textarea.selectionStart = textarea.selectionEnd = cursorPos + variable.length;
            counter.textContent = `${textarea.value.length}/${maxLength}`;
            usedVariables.add(variableNumber);
            variableValues.set(variableNumber, "");
            addVariableField(variableNumber);
        }
    }
    function addVariableField(variableNumber, initialValue = "") {
        let variableContainer = document.getElementById("variableContainer");

        if (!variableContainer) {
            variableContainer = document.createElement("div");
            variableContainer.id = "variableContainer";
            variableContainer.className = "mt-2";
            let buttonContainer = titleContainer.querySelector(".text-end");
            if (buttonContainer) {
                buttonContainer.insertAdjacentElement("afterend", variableContainer);
            } else {
                titleTextarea.parentElement.parentElement.appendChild(variableContainer);
            }
        }

        if (!document.getElementById(`variableField${variableNumber}`)) {
            let wrapper = document.createElement("div");
            wrapper.className = "mt-2";

            let newField = document.createElement("input");
            newField.type = "text";
            newField.className = "form-control";
            newField.placeholder = `Enter value for Variable Name {{${variableNumber}}}`;
            newField.id = `variableField${variableNumber}`;
            newField.dataset.variable = `{{${variableNumber}}}`;
            newField.value = initialValue;

            let errorSpan = document.createElement("div");
            errorSpan.className = "text-danger small mt-1";

            // Validation function
            function validateInput() {
                const value = newField.value.trim();

                if (!value) {
                    errorSpan.textContent = "This field is required.";
                } else if (value.length < 2) {
                    errorSpan.textContent = "Minimum 2 characters required.";
                } else if (!/^[A-Za-z0-9_]+$/.test(value)) {
                    errorSpan.textContent = "Only letters, numbers, and underscore (_) allowed.";
                } else if (/^\d+$/.test(value)) {
                    errorSpan.textContent = "Only numbers are not allowed.";
                } else if (!isValueUnique(variableNumber, value)) {
                    errorSpan.textContent = "Duplicate value is not allowed.";
                } else {
                    errorSpan.textContent = "";
                }
            }

            // Events
            newField.addEventListener("input", validateInput);

            newField.addEventListener("blur", function () {
                let trimmedValue = newField.value.trim();

                if (!trimmedValue) {
                    errorSpan.textContent = "This field is required.";
                    newField.value = "";
                    return;
                }

                if (
                    trimmedValue.length >= 2 &&
                    /^[A-Za-z0-9_]+$/.test(trimmedValue) &&
                    !/^\d+$/.test(trimmedValue) &&
                    isValueUnique(variableNumber, trimmedValue)
                ) {
                    variableValues.set(variableNumber, trimmedValue);
                    updateTextareaValue();
                } else {
                    if (!isValueUnique(variableNumber, trimmedValue)) {
                        errorSpan.textContent = "Duplicate value is not allowed.";
                    }
                    newField.value = "";
                }
            });

            wrapper.appendChild(newField);
            wrapper.appendChild(errorSpan);
            variableContainer.appendChild(wrapper);

            // 🔸 Trigger immediate validation
            validateInput();
        }
    }
    function isValueUnique(variableNumber, value) {
        if (value === "") return true;
        for (let [key, val] of variableValues) {
            if (key !== variableNumber && val === value) {
                return false;
            }
        }
        return true;
    }
    function updateTextareaValue() {
        let updatedText = titleTextarea.value;
        variableValues.forEach((value, key) => {
            let variablePattern = new RegExp(`{{${key}}}`, "g");
            updatedText = updatedText.replace(variablePattern, value || `{{${key}}}`);
        });
        titleTextarea.value = updatedText;
        updateCharCount();
        checkAndRemoveFields();
    }
    function checkAndRemoveFields() {
        let fields = document.querySelectorAll("#variableContainer input[data-variable]");
        fields.forEach(field => {
            let variable = field.dataset.variable;
            let variableNumber = parseInt(variable.match(/\d+/)[0], 10);
            if (!titleTextarea.value.includes(variable)) {
                field.remove();
                usedVariables.delete(variableNumber);
                variableValues.delete(variableNumber);
                removedVariables.push(variableNumber);
                removedVariables.sort((a, b) => a - b);
            }
        });

        if (document.querySelectorAll("#variableContainer input").length === 0) {
            let variableContainer = document.getElementById("variableContainer");
            if (variableContainer) {
                variableContainer.remove();
            }
        }
        reindexVariables();
    }
    function loadExistingVariablesFromModel() {
        if (window.templateModel && window.templateModel.component) {
            try {
                let componentData = typeof window.templateModel.component === 'string'
                    ? JSON.parse(window.templateModel.component)
                    : window.templateModel.component;

                if (componentData && Array.isArray(componentData.cards) && componentData.cards.length > 0) {
                    const firstCard = componentData.cards[0];

                    // Set the card title
                    if (firstCard.cardTitle) {
                        titleTextarea.value = firstCard.cardTitle.trim();
                        updateCharCount();
                    }

                    // Load titleVariables (for cardTitle)
                    if (Array.isArray(firstCard.titleVariables)) {
                        firstCard.titleVariables.forEach(varObj => {
                            Object.entries(varObj).forEach(([key, value]) => {
                                let variableNumber = parseInt(key.match(/\d+/)[0], 10);
                                if (!usedVariables.has(variableNumber)) {
                                    usedVariables.add(variableNumber);
                                    variableValues.set(variableNumber, value);
                                    addVariableField(variableNumber, value);
                                }
                            });
                        });
                    }
                }
            } catch (error) {
                console.error("Error loading cardTitle and variables:", error);
            }
        }
    }

    // Load existing variables from the model
    loadExistingVariablesFromModel();

    // Add variable button event listener
    document.getElementById("addVariable").addEventListener("click", function () {
        addVariable(titleTextarea, titleCharCount, maxTitleLength);
    });

    // Textarea input event listener
    titleTextarea.addEventListener("input", function () {
        checkAndGenerateFields();
        checkAndRemoveFields();
    });

    // New function to generate fields based on textarea content
    function checkAndGenerateFields() {
        const variableRegex = /{{(\d+)}}/g;
        let match;
        let foundVariables = new Set();

        while ((match = variableRegex.exec(titleTextarea.value)) !== null) {
            let variableNumber = parseInt(match[1], 10);
            foundVariables.add(variableNumber);
            if (!usedVariables.has(variableNumber)) {
                usedVariables.add(variableNumber);
                addVariableField(variableNumber);
            }
        }

        usedVariables.forEach(variableNumber => {
            if (!foundVariables.has(variableNumber)) {
                usedVariables.delete(variableNumber);
            }
        });
    }

    // Call checkAndGenerateFields on initial load to generate fields from existing text
    checkAndGenerateFields();

    // Function to reindex variables
    function reindexVariables() {
        let currentVariables = Array.from(usedVariables).sort((a, b) => a - b);
        let newText = titleTextarea.value;
        let newVariableValues = new Map();
        let newUsedVariables = new Set();
        let variableContainer = document.getElementById("variableContainer");

        if (currentVariables.length > 0 && variableContainer) {
            variableContainer.innerHTML = "";

            let replacements = {};

            currentVariables.forEach((oldVarNum, index) => {
                let newVarNum = index + 1;
                if (oldVarNum !== newVarNum) {
                    replacements[`{{${oldVarNum}}}`] = `{{${newVarNum}}}`;
                }
            });

            // Replace old variables in textarea with new reindexed ones
            Object.keys(replacements).forEach(oldVar => {
                let regex = new RegExp(oldVar.replace(/[{}]/g, '\\$&'), "g");
                newText = newText.replace(regex, replacements[oldVar]);
            });

            // Rebuild variable fields
            currentVariables.forEach((oldVarNum, index) => {
                let newVarNum = index + 1;
                let value = variableValues.get(oldVarNum);
                newVariableValues.set(newVarNum, value);
                addVariableField(newVarNum, value);
                newUsedVariables.add(newVarNum);
            });

            titleTextarea.value = newText;
            variableValues = newVariableValues;
            usedVariables = newUsedVariables;
            updateCharCount(); // <- Update character counter
        }
    }
});

//card desc add var
document.addEventListener("DOMContentLoaded", function () {
    let descTextarea = document.getElementById("CardDescription");
    let descCharCount = document.getElementById("descCharCount");
    let maxDescLength = 2500;
    let descContainer = descTextarea.closest(".col-md-12");
    let descUsedVariables = new Set();
    let descVariableValues = new Map();
    let descRemovedVariables = [];
    let descVariableContainer;

    function updateDescCharCount() {
        descCharCount.textContent = `${descTextarea.value.length}/${maxDescLength}`;
    }
    function getNextDescVariableNumber() {
        let allUsed = new Set([
            ...Array.from(descUsedVariables),
            ...Array.from(descVariableValues.keys())
        ]);
        let max = allUsed.size > 0 ? Math.max(...allUsed) : 0;
        return max + 1;
    }
    function addDescVariable(textarea, counter, maxLength) {
        let cursorPos = textarea.selectionStart;
        let textBefore = textarea.value.substring(0, cursorPos);
        let textAfter = textarea.value.substring(cursorPos);
        let variableNumber = getNextDescVariableNumber();
        let variable = `{{${variableNumber}}}`;

        if (textarea.value.length + variable.length <= maxLength) {
            textarea.value = textBefore + variable + textAfter;
            textarea.focus();
            textarea.selectionStart = textarea.selectionEnd = cursorPos + variable.length;
            counter.textContent = `${textarea.value.length}/${maxLength}`;
            descUsedVariables.add(variableNumber);
            descVariableValues.set(variableNumber, "");
            addDescVariableField(variableNumber);
        }
    }
    function addDescVariableField(variableNumber, initialValue = "") {
        if (!descVariableContainer) {
            descVariableContainer = document.createElement("div");
            descVariableContainer.id = "descVariableContainer";
            descVariableContainer.className = "mt-2";
            let buttonContainer = descContainer.querySelector(".text-end");
            if (buttonContainer) {
                buttonContainer.insertAdjacentElement("afterend", descVariableContainer);
            } else {
                descTextarea.parentElement.parentElement.appendChild(descVariableContainer);
            }
        }

        if (!document.getElementById(`descVariableField${variableNumber}`)) {
            let wrapper = document.createElement("div");
            wrapper.className = "mt-2";

            let newField = document.createElement("input");
            newField.type = "text";
            newField.className = "form-control";
            newField.placeholder = `Enter value for Variable Name {{${variableNumber}}}`;
            newField.id = `descVariableField${variableNumber}`;
            newField.dataset.variable = `{{${variableNumber}}}`;
            newField.value = initialValue;

            let errorSpan = document.createElement("div");
            errorSpan.className = "text-danger small mt-1";

            // Reusable validation function
            function validateInput() {
                const value = newField.value.trim();

                if (!value) {
                    errorSpan.textContent = "This field is required.";
                } else if (value.length < 2) {
                    errorSpan.textContent = "Minimum 2 characters required.";
                } else if (!/^[A-Za-z0-9_]+$/.test(value)) {
                    errorSpan.textContent = "Only letters, numbers, and underscore (_) allowed.";
                } else if (/^\d+$/.test(value)) {
                    errorSpan.textContent = "Only numbers are not allowed.";
                } else if (!isDescValueUnique(variableNumber, value)) {
                    errorSpan.textContent = "Duplicate value is not allowed.";
                } else {
                    errorSpan.textContent = "";
                }
            }

            // Input event
            newField.addEventListener("input", validateInput);

            // Blur event with uniqueness & validity checks
            newField.addEventListener("blur", function () {
                let trimmedValue = newField.value.trim();

                if (!trimmedValue) {
                    errorSpan.textContent = "This field is required.";
                    newField.value = "";
                    return;
                }

                if (
                    trimmedValue.length >= 2 &&
                    /^[A-Za-z0-9_]+$/.test(trimmedValue) &&
                    !/^\d+$/.test(trimmedValue) &&
                    isDescValueUnique(variableNumber, trimmedValue)
                ) {
                    descVariableValues.set(variableNumber, trimmedValue);
                    updateDescTextareaValue();
                } else {
                    if (!isDescValueUnique(variableNumber, trimmedValue)) {
                        errorSpan.textContent = "Duplicate value is not allowed.";
                    }
                    newField.value = "";
                }
            });

            wrapper.appendChild(newField);
            wrapper.appendChild(errorSpan);
            descVariableContainer.appendChild(wrapper);

            // 🔸 Trigger validation immediately on load
            validateInput();
        }
    }

    function isDescValueUnique(variableNumber, value) {
        if (value === "") return true;
        for (let [key, val] of descVariableValues) {
            if (key !== variableNumber && val === value) {
                return false;
            }
        }
        return true;
    }
    function updateDescTextareaValue() {
        let updatedText = descTextarea.value;
        descVariableValues.forEach((value, key) => {
            let variablePattern = new RegExp(`{{${key}}}`, "g");
            updatedText = updatedText.replace(variablePattern, value || `{{${key}}}`);
        });
        descTextarea.value = updatedText;
        updateDescCharCount();
        checkAndRemoveDescFields();
    }
    function checkAndRemoveDescFields() {
        let fields = document.querySelectorAll("#descVariableContainer input[data-variable]");
        fields.forEach(field => {
            let variable = field.dataset.variable;
            let variableNumber = parseInt(variable.match(/\d+/)[0], 10);
            if (!descTextarea.value.includes(variable)) {
                field.remove();
                descUsedVariables.delete(variableNumber);
                descVariableValues.delete(variableNumber);
                descRemovedVariables.push(variableNumber);
                descRemovedVariables.sort((a, b) => a - b);
            }
        });

        if (document.querySelectorAll("#descVariableContainer input").length === 0) {
            if (descVariableContainer) {
                descVariableContainer.remove();
                descVariableContainer = null;
            }
        }
        reindexDescVariables();
    }
    function loadExistingDescVariablesFromModel() {
        if (window.templateModel && window.templateModel.component) {
            try {
                let componentData = typeof window.templateModel.component === 'string'
                    ? JSON.parse(window.templateModel.component)
                    : window.templateModel.component;

                if (componentData && Array.isArray(componentData.cards) && componentData.cards.length > 0) {
                    const firstCard = componentData.cards[0];

                    // Set card description
                    if (firstCard.cardDescription) {
                        descTextarea.value = firstCard.cardDescription.trim();
                        updateDescCharCount();
                    }

                    // Load description variables (descVariables)
                    if (Array.isArray(firstCard.descVariables)) {
                        firstCard.descVariables.forEach(varObj => {
                            Object.entries(varObj).forEach(([key, value]) => {
                                let variableNumber = parseInt(key.match(/\d+/)[0], 10);
                                if (!descUsedVariables.has(variableNumber)) {
                                    descUsedVariables.add(variableNumber);
                                    descVariableValues.set(variableNumber, value);
                                    addDescVariableField(variableNumber, value);
                                }
                            });
                        });
                    }
                }
            } catch (error) {
                console.error("Error loading description variables:", error);
            }
        }
    }


    // Load existing variables from the model for description
    loadExistingDescVariablesFromModel();

    // Add variable button event listener for description
    document.getElementById("addVar").addEventListener("click", function () {
        addDescVariable(descTextarea, descCharCount, maxDescLength);
    });

    // Textarea input event listener for description
    descTextarea.addEventListener("input", function () {
        updateDescCharCount();
        checkAndGenerateDescFields();
        checkAndRemoveDescFields();
    });

    // New function to generate fields based on textarea content
    function checkAndGenerateDescFields() {
        const variableRegex = /{{(\d+)}}/g;
        let match;
        let foundVariables = new Set();

        while ((match = variableRegex.exec(descTextarea.value)) !== null) {
            let variableNumber = parseInt(match[1], 10);
            foundVariables.add(variableNumber);
            if (!descUsedVariables.has(variableNumber)) {
                descUsedVariables.add(variableNumber);
                addDescVariableField(variableNumber);
            }
        }

        descUsedVariables.forEach(variableNumber => {
            if (!foundVariables.has(variableNumber)) {
                descUsedVariables.delete(variableNumber);
            }
        });
    }

    // Call checkAndGenerateDescFields on initial load to generate fields from existing text
    checkAndGenerateDescFields();
    function reindexDescVariables() {
        let currentVariables = Array.from(descUsedVariables).sort((a, b) => a - b);
        let newText = descTextarea.value;
        let newVariableValues = new Map();
        let newUsedVariables = new Set();
        let variableContainer = document.getElementById("descVariableContainer");

        if (currentVariables.length > 0 && variableContainer) {
            variableContainer.innerHTML = "";
            let replacements = {};

            currentVariables.forEach((oldVarNum, index) => {
                let newVarNum = index + 1;
                if (oldVarNum !== newVarNum) {
                    replacements[`{{${oldVarNum}}}`] = `{{${newVarNum}}}`;
                }
            });

            Object.keys(replacements).forEach(oldVar => {
                let regex = new RegExp(oldVar.replace(/[{}]/g, '\\$&'), "g");
                newText = newText.replace(regex, replacements[oldVar]);
            });

            currentVariables.forEach((oldVarNum, index) => {
                let newVarNum = index + 1;
                let value = descVariableValues.get(oldVarNum);
                newVariableValues.set(newVarNum, value);
                addDescVariableField(newVarNum, value);
                newUsedVariables.add(newVarNum);
            });

            descTextarea.value = newText;
            descVariableValues = newVariableValues;
            descUsedVariables = newUsedVariables;
            updateDescCharCount();
        }
    }
});

//text message add var
document.addEventListener("DOMContentLoaded", function () {
    let textMessageTextarea = document.getElementById("TextMessage");
    let textMessageCharCount = document.getElementById("textMessageCharCount");
    let maxTextMessageLength = 1000;
    let textMessageContainer = textMessageTextarea.closest(".col-md-12");
    let usedVariables = new Set();
    let variableValues = new Map();
    let removedVariables = [];
    let textMessageVariableContainer;

    function updateCharCount() {
        textMessageCharCount.textContent = `${textMessageTextarea.value.length}/${maxTextMessageLength}`;
    }
    function getNextVariableNumber() {
        let allUsed = new Set([
            ...Array.from(usedVariables),
            ...Array.from(variableValues.keys())
        ]);
        let max = allUsed.size > 0 ? Math.max(...allUsed) : 0;
        return max + 1;
    }
    function addVariable(textarea, counter, maxLength) {
        let cursorPos = textarea.selectionStart;
        let textBefore = textarea.value.substring(0, cursorPos);
        let textAfter = textarea.value.substring(cursorPos);
        let variableNumber = getNextVariableNumber();
        let variable = `{{${variableNumber}}}`;

        if (textarea.value.length + variable.length <= maxLength) {
            textarea.value = textBefore + variable + textAfter;
            textarea.focus();
            textarea.selectionStart = textarea.selectionEnd = cursorPos + variable.length;
            counter.textContent = `${textarea.value.length}/${maxLength}`;
            usedVariables.add(variableNumber);
            variableValues.set(variableNumber, "");
            addVariableField(variableNumber);
        }
    }
    function addVariableField(variableNumber, initialValue = "") {
        if (!textMessageVariableContainer) {
            textMessageVariableContainer = document.createElement("div");
            textMessageVariableContainer.id = "textMessageVariableContainer";
            textMessageVariableContainer.className = "mt-2";
            let buttonContainer = textMessageContainer.querySelector(".text-end");
            if (buttonContainer) {
                buttonContainer.insertAdjacentElement("afterend", textMessageVariableContainer);
            } else {
                textMessageTextarea.parentElement.parentElement.appendChild(textMessageVariableContainer);
            }
        }

        if (!document.getElementById(`textMessageVariableField${variableNumber}`)) {
            let wrapper = document.createElement("div");
            wrapper.className = "mt-2";

            let newField = document.createElement("input");
            newField.type = "text";
            newField.className = "form-control";
            newField.placeholder = `Enter value for Variable Name {{${variableNumber}}}`;
            newField.id = `textMessageVariableField${variableNumber}`;
            newField.dataset.variable = `{{${variableNumber}}}`;
            newField.value = initialValue;

            let errorSpan = document.createElement("div");
            errorSpan.className = "text-danger small mt-1";

            // Validation function
            function validateInput() {
                const value = newField.value.trim();

                if (!value) {
                    errorSpan.textContent = "This field is required.";
                } else if (value.length < 2) {
                    errorSpan.textContent = "Minimum 2 characters required.";
                } else if (!/^[A-Za-z0-9_]+$/.test(value)) {
                    errorSpan.textContent = "Only letters, numbers, and underscore (_) allowed.";
                } else if (/^\d+$/.test(value)) {
                    errorSpan.textContent = "Only numbers are not allowed.";
                } else if (!isValueUnique(variableNumber, value)) {
                    errorSpan.textContent = "Duplicate value is not allowed.";
                } else {
                    errorSpan.textContent = "";
                }
            }

            // Real-time validation
            newField.addEventListener("input", validateInput);

            // Final check on blur
            newField.addEventListener("blur", function () {
                let trimmedValue = newField.value.trim();

                if (!trimmedValue) {
                    errorSpan.textContent = "This field is required.";
                    newField.value = "";
                    return;
                }

                if (
                    trimmedValue.length >= 2 &&
                    /^[A-Za-z0-9_]+$/.test(trimmedValue) &&
                    !/^\d+$/.test(trimmedValue) &&
                    isValueUnique(variableNumber, trimmedValue)
                ) {
                    variableValues.set(variableNumber, trimmedValue);
                    updateTextareaValue();
                    errorSpan.textContent = "";
                } else {
                    if (!isValueUnique(variableNumber, trimmedValue)) {
                        errorSpan.textContent = "Duplicate value is not allowed.";
                    }
                    newField.value = "";
                }
            });

            wrapper.appendChild(newField);
            wrapper.appendChild(errorSpan);
            textMessageVariableContainer.appendChild(wrapper);

            // 🔸 Trigger validation immediately
            validateInput();
        }
    }

    function isValueUnique(variableNumber, value) {
        if (value === "") return true;
        for (let [key, val] of variableValues) {
            if (key !== variableNumber && val === value) {
                return false;
            }
        }
        return true;
    }
    function updateTextareaValue() {
        let updatedText = textMessageTextarea.value;

        variableValues.forEach((value, key) => {
            let variablePattern = new RegExp(`{{${key}}}`, "g");
            updatedText = updatedText.replace(variablePattern, value || `{{${key}}}`);
        });

        textMessageTextarea.value = updatedText;
        updateCharCount();
        checkAndRemoveFields();
    }
    function checkAndRemoveFields() {
        let fields = document.querySelectorAll("#textMessageVariableContainer input[data-variable]");
        fields.forEach(field => {
            let variable = field.dataset.variable;
            let variableNumber = parseInt(variable.match(/\d+/)[0], 10);
            if (!textMessageTextarea.value.includes(variable)) {
                field.remove();
                usedVariables.delete(variableNumber);
                variableValues.delete(variableNumber);
                removedVariables.push(variableNumber);
                removedVariables.sort((a, b) => a - b);
            }
        });

        if (document.querySelectorAll("#textMessageVariableContainer input").length === 0) {
            if (textMessageVariableContainer) {
                textMessageVariableContainer.remove();
                textMessageVariableContainer = null;
            }
        }
        reindexTextMessageVariables();
    }
    function loadExistingTextMessageVariablesFromModel() {
        if (window.templateModel && window.templateModel.component) {
            try {
                let componentData = typeof window.templateModel.component === 'string'
                    ? JSON.parse(window.templateModel.component)
                    : window.templateModel.component;

                if (componentData && componentData.textMessage) {
                    textMessageTextarea.value = componentData.textMessage.trim();
                    updateCharCount();

                    if (Array.isArray(componentData.textMessageVarValue)) {
                        componentData.textMessageVarValue.forEach(varObj => {
                            Object.entries(varObj).forEach(([key, value]) => {
                                let variableNumber = parseInt(key.match(/\d+/)[0], 10);
                                if (!usedVariables.has(variableNumber)) {
                                    usedVariables.add(variableNumber);
                                    variableValues.set(variableNumber, value);
                                    addVariableField(variableNumber, value);
                                }
                            });
                        });
                    }
                }
            } catch (error) {
                console.error("Error loading text message variables:", error);
            }
        }
    }

    // Load existing variables from the model for text message
    loadExistingTextMessageVariablesFromModel();

    document.getElementById("addTextVar").addEventListener("click", function () {
        addVariable(textMessageTextarea, textMessageCharCount, maxTextMessageLength);
    });

    textMessageTextarea.addEventListener("input", function () {
        updateCharCount();
        checkAndGenerateFields();
        checkAndRemoveFields();
    });
    function checkAndGenerateFields() {
        const variableRegex = /{{(\d+)}}/g;
        let match;
        let foundVariables = new Set();

        while ((match = variableRegex.exec(textMessageTextarea.value)) !== null) {
            let variableNumber = parseInt(match[1], 10);
            foundVariables.add(variableNumber);
            if (!usedVariables.has(variableNumber)) {
                usedVariables.add(variableNumber);
                addVariableField(variableNumber);
            }
        }

        usedVariables.forEach(variableNumber => {
            if (!foundVariables.has(variableNumber)) {
                usedVariables.delete(variableNumber);
            }
        });
    }

    checkAndGenerateFields();
    function reindexTextMessageVariables() {
        let currentVariables = Array.from(usedVariables).sort((a, b) => a - b);
        let newText = textMessageTextarea.value;
        let newVariableValues = new Map();
        let newUsedVariables = new Set();
        let variableContainer = document.getElementById("textMessageVariableContainer");

        if (currentVariables.length > 0 && variableContainer) {
            variableContainer.innerHTML = "";
            let replacements = {};

            currentVariables.forEach((oldVarNum, index) => {
                let newVarNum = index + 1;
                if (oldVarNum !== newVarNum) {
                    replacements[`{{${oldVarNum}}}`] = `{{${newVarNum}}}`;
                }
            });

            Object.keys(replacements).forEach(oldVar => {
                let regex = new RegExp(oldVar.replace(/[{}]/g, '\\$&'), "g");
                newText = newText.replace(regex, replacements[oldVar]);
            });

            currentVariables.forEach((oldVarNum, index) => {
                let newVarNum = index + 1;
                let value = variableValues.get(oldVarNum);
                newVariableValues.set(newVarNum, value);
                addVariableField(newVarNum, value);
                newUsedVariables.add(newVarNum);
            });

            textMessageTextarea.value = newText;
            variableValues = newVariableValues;
            usedVariables = newUsedVariables;
            updateCharCount();
        }
    }
});

//emoji 
document.addEventListener("DOMContentLoaded", function () {
    const textAreas = {
        textcard: document.getElementById("textcard"),
        CardDescription: document.getElementById("CardDescription"),
        TextMessage: document.getElementById("TextMessage")
    };

    const charCounts = {
        textcard: document.getElementById("charCount"),
        CardDescription: document.getElementById("descCharCount"),
        TextMessage: document.getElementById("textMessageCharCount")
    };

    const maxLengths = {
        textcard: 120,
        CardDescription: 2500,
        TextMessage: 1000
    };

    // Create separate emoji pickers for each field
    const pickerContainers = {
        textcard: document.getElementById("emojiPickerTitle"),
        CardDescription: document.getElementById("emojiPickerDesc"),
        TextMessage: document.getElementById("emojiPickerTextMessage")
    };

    const pickers = {
        textcard: new EmojiMart.Picker({
            onEmojiSelect: emoji => {
                insertAtCursor(textAreas.textcard, emoji.native);
                updateCharCount(textAreas.textcard);
            },
            skin: 3,
            theme: "light"
        }),
        CardDescription: new EmojiMart.Picker({
            onEmojiSelect: emoji => {
                insertAtCursor(textAreas.CardDescription, emoji.native);
                updateCharCount(textAreas.CardDescription);
            },
            skin: 3,
            theme: "light"
        }),
        TextMessage: new EmojiMart.Picker({
            onEmojiSelect: emoji => {
                insertAtCursor(textAreas.TextMessage, emoji.native);
                updateCharCount(textAreas.TextMessage);
            },
            skin: 3,
            theme: "light"
        })
    };

    // Append pickers to their respective containers
    pickerContainers.textcard.appendChild(pickers.textcard);
    pickerContainers.CardDescription.appendChild(pickers.CardDescription);
    pickerContainers.TextMessage.appendChild(pickers.TextMessage);

    // Handle Emoji Button Clicks
    document.querySelectorAll(".emojiBtn").forEach(btn => {
        btn.addEventListener("click", function (event) {
            event.stopPropagation();

            const targetId = this.dataset.target; // Get target textarea ID
            const pickerContainer = pickerContainers[targetId]; // Get corresponding picker

            // Hide all pickers first
            hideAllPickers();

            // Toggle Picker Visibility
            pickerContainer.style.display = pickerContainer.style.display === "none" ? "block" : "none";
        });
    });

    // Hide all pickers when clicking outside
    document.addEventListener("click", function (event) {
        if (!event.target.classList.contains("emojiBtn") && !event.target.closest(".emojiPickerContainer")) {
            hideAllPickers();
        }
    });

    // Function to hide all pickers
    function hideAllPickers() {
        Object.values(pickerContainers).forEach(container => {
            container.style.display = "none";
        });
    }

    // Function to insert emoji at cursor position
    function insertAtCursor(input, text) {
        if (document.selection) {
            input.focus();
            let sel = document.selection.createRange();
            sel.text = text;
        } else if (input.selectionStart || input.selectionStart === 0) {
            let startPos = input.selectionStart;
            let endPos = input.selectionEnd;
            input.value = input.value.substring(0, startPos) + text + input.value.substring(endPos, input.value.length);
            input.selectionStart = input.selectionEnd = startPos + text.length;
        } else {
            input.value += text;
        }
    }

    // Function to update character count
    function updateCharCount(textArea) {
        const id = textArea.id;
        const text = textArea.value;
        let totalCount = text.length;

        // Prevent typing more than max allowed characters
        if (totalCount > maxLengths[id]) {
            textArea.value = text.substring(0, maxLengths[id]);
            totalCount = maxLengths[id];
        }

        charCounts[id].innerText = `${totalCount}/${maxLengths[id]}`;
    }

    // Listen for input changes
    Object.values(textAreas).forEach(textArea => {
        textArea.addEventListener("input", () => updateCharCount(textArea));
    });
});

//10 card 
let activeCard = null;
let cardHistory = [];
let cardCount = 0;
const maxCards = 11;
const cardImages = []; // To store cropped image URLs for each card

//edit for card load 
document.addEventListener("DOMContentLoaded", function () {
    if (window.templateModel?.cards?.length > 0) {
        loadExistingCardsFromModel(); // Load all existing cards once on page load
        updateRichCardPreview();      // Update preview after loading cards
    }
});
function updateHeader() {
    let header = document.getElementById('header');

    // Create header container if not present
    if (!header) {
        header = document.createElement('div');
        header.id = 'header';
        const cardContainer = document.getElementById("mainCard");
        if (cardContainer && cardContainer.parentNode) {
            cardContainer.parentNode.insertBefore(header, cardContainer);
        } else {
            return;
        }
    }

    // Clear current header content
    header.innerHTML = '';

    // Hide if no cards
    if (!cardHistory || cardHistory.length === 0) {
        header.style.display = 'none';
        return;
    }

    // Build tabs
    cardHistory.forEach(cardId => {
        if (!cardId.startsWith("card")) return;

        let cardNum = cardId.replace('card', '').trim();
        if (isNaN(cardNum) || cardNum === "") return;

        const cardTab = document.createElement('div');
        cardTab.className = 'card-tab';
        cardTab.onclick = () => showCard(cardId);

        const cardText = document.createElement('span');
        cardText.innerText = `Card ${cardNum}`;

        const closeBtn = document.createElement('button');
        closeBtn.innerText = 'X';
        closeBtn.className = 'close-btn';
        closeBtn.onclick = (event) => {
            event.stopPropagation();
            closeCard(cardId);
        };

        if (cardId === activeCard) {
            cardTab.classList.add('active-card');
        }

        cardTab.appendChild(cardText);
        cardTab.appendChild(closeBtn);
        header.appendChild(cardTab);
    });

    header.style.display = 'block';
}

// Enhanced showCard function with debug logs
function showCard(cardId) {

    if (activeCard) {
        const prevCard = document.getElementById(activeCard);
        if (prevCard) {
            prevCard.style.display = 'none';
        }
    }

    const currentCard = document.getElementById(cardId);
    if (currentCard) {
        currentCard.style.display = 'block';
    } else {
        return;
    }

    activeCard = cardId;

    if (!cardHistory.includes(cardId)) {
        cardHistory.push(cardId);
    }

    updateHeader(); // Ensure the active card gets updated in the header
}

// edit cards load 
function loadExistingCardsFromModel() {
    console.log('loadExistingCardsFromModel called');

    if (window.templateModel && window.templateModel.component) {
        try {
            let componentData = typeof window.templateModel.component === 'string'
                ? JSON.parse(window.templateModel.component)
                : window.templateModel.component;

            console.log('Component data loaded:', componentData);

            if (Array.isArray(componentData.cards)) {
                const cardContainer = document.getElementById("mainCard");
                if (!cardContainer) return;

                cardContainer.innerHTML = '';
                cardCount = 0;
                cardHistory = [];
                activeCard = null;

                componentData.cards.forEach((card, index) => {
                    cardCount++;
                    let cardId = `card${cardCount}`;
                    console.log(`Creating card: ${cardId}`);

                    let cardDiv = document.createElement("div");
                    cardDiv.className = "cards";
                    cardDiv.id = cardId;
                    cardDiv.style.display = 'none';

                    let cardContent = `
                     <div class="col-md-12 mb-3">
                     <label class="form-label">Image/Video</label>
                    <div style="display: flex; align-items: center; gap: 10px;">
	                    <input id="MediaUploadInput${cardCount}" class="form-control" type="file" accept="image/jpeg, image/png, image/jpg, video/mp4, video/webm, video/ogg" required>
                       </div>
                            <span id="validationNote" style="font-size: 0.875rem; color: darkblue;">
                                [Allowed: Images up to 2MB (4:3 aspect ratio, 1440x1080px), Videos up to 10MB.]
                            </span>

                         <span id="fileError${cardCount}" style="color: red; display: none;"></span>
                      <input type="hidden" id="filepath${cardCount}" name="filepath" value="@Model.FilePath" />
                     </div>
                     <div class="mb-3" style="display: none;">
		                    <label class="form-label">Video Thumbnail</label>
		                    <input id="thumbnailimage${cardCount}" class="form-control" type="file" accept="image/jpeg, image/png, image/jpg">
	                    </div>
                     <div id="customModal${cardCount}" class="modal" style="display: none;">
                         <div class="modal-content">
                             <div class="modal-header">
                                 <span class="modal-title">Media Editor</span>
                                 <span class="close" id="closeModal${cardCount}">&times;</span>
                             </div>
                             <div class="modal-body">
                                 <div class="media-container">
                                     <img id="cropperImage${cardCount}" style="max-width: 100%; display: none;">
                                     <video id="videoPlayer${cardCount}" controls style="max-width: 100%; display: none;"></video>
                                 </div>
                             </div>
                             <div class="modal-footer">
                                 <button type="button" class="btnn" id="rotateLeft${cardCount}">↺</button>
                                 <button type="button" class="btnn" id="rotateRight${cardCount}">↻</button>
                                 <button type="button" class="btnn" id="flipHorizontal${cardCount}">⇆</button>
                                 <button type="button" class="btnn" id="flipVertical${cardCount}">⇅</button>
                                 <button type="button" class="btnn" id="zoomIn${cardCount}">+</button>
                                 <button type="button" class="btnn" id="zoomOut${cardCount}">-</button>
                                 <button type="button" class="btnn" id="refreshMedia${cardCount}">⟳</button>
                                 <button type="button" class="btn apply" id="applyCrop${cardCount}">Apply</button>
                             </div>
                         </div>
                     </div>
                     <div class="col-md-12 mb-3">
                         <label class="form-label">Card Title</label>
                         <span id="charCount${cardCount}" class="text-muted float-end">0/40</span>
                         <div class="mb-3">
                             <textarea class="form-control text-area" id="textcard${cardCount}" rows="2" maxlength="40" required placeholder="Card ${cardCount}"></textarea>
                         </div>
                         <div class="text-end">
                             <button type="button" class="btn btn-sm btn-outline-primary" id="addVariable${cardCount}">+ Add Variable</button>
                             <button type="button" class="btn btn-sm btn-outline-secondary emojiBtn" id="emojiBtnTitle${cardCount}" data-target="textcard${cardCount}">😀</button>
                         </div>
                         <div class="cardvariableContainer mt-2" id="cardvariableContainer${cardCount}"></div>
                         <div class="emojiPickerContainer" id="emojiPickerTitle${cardCount}" style="display: none; position: absolute; z-index: 2500;"></div>
                     </div>
                     <div class="col-md-12 mb-3">
                         <label class="form-label">Card Description</label>
                         <span id="descCharCount${cardCount}" class="text-muted float-end">0/118</span>
                         <div class="mb-3">
                             <textarea class="form-control text-area" id="CardDescription${cardCount}" rows="3" maxlength="118" required placeholder="Description for Card ${cardCount}"></textarea>
                         </div>
                         <div class="text-end">
                             <button type="button" class="btn btn-sm btn-outline-primary" id="addVar${cardCount}">+ Add Variable</button>
                             <button type="button" class="btn btn-sm btn-outline-secondary emojiBtn" id="emojiBtnDesc${cardCount}" data-target="CardDescription${cardCount}">😀</button>
                         </div>
                         <div class="carddescVariableContainer mt-2" id="carddescVariableContainer${cardCount}"></div>
                         <div class="emojiPickerContainer" id="emojiPickerDesc${cardCount}" style="display: none; position: absolute; z-index: 2500;"></div>
                     </div>
                     <div class="container col-md-12">
                         <div class="custom-card">
                             <div class="d-flex justify-content-between align-items-center">
                                 <h6 class="text-primary">Suggested Action/Reply Button</h6>
                                 <button type="button" class="btn btn-sm btn-outline-primary" id="addBtn${cardCount}">+ Add Suggestion</button>
                             </div>
                             <hr style="margin:6px;">
                             <div class="text-center py-3 border rounded" id="suggCardContainer${cardCount}">
                                 <p class="mb-0" id="noActionsCard${cardCount}">There are no suggested actions yet</p>
                             </div>
                             <div class="d-flex justify-content-center mt-3 gap-3">
                                 <button type="button" class="btn btn-sm btn-outline-primary" id="cancelSuggCard${cardCount}">Cancel</button>
                             </div>
                         </div>
                     </div>`;

                    cardDiv.innerHTML = cardContent;
                    cardContainer.appendChild(cardDiv);

                    // Populate title and description
                    if (card.cardTitle) {
                        const titleTextArea = document.getElementById(`textcard${cardCount}`);
                        if (titleTextArea) titleTextArea.value = card.cardTitle.trim();
                    }

                    if (card.cardDescription) {
                        const descTextArea = document.getElementById(`CardDescription${cardCount}`);
                        if (descTextArea) descTextArea.value = card.cardDescription.trim();
                    }

                    // Add title variables
                    if (Array.isArray(card.titleVariables)) {
                        const titleContainer = document.getElementById(`cardvariableContainer${cardCount}`);
                        if (titleContainer) {
                            card.titleVariables.forEach(varObj => {
                                Object.entries(varObj).forEach(([key, value]) => {
                                    const varNum = parseInt(key.match(/\d+/)?.[0] || "0");
                                    if (!isNaN(varNum) && value) {
                                        const input = createVariableInput(varNum, value, `cardTitleVar${cardCount}_${varNum}`);
                                        titleContainer.appendChild(input);
                                    }
                                });
                            });
                        }
                    }

                    // Add description variables
                    if (Array.isArray(card.descVariables)) {
                        const descContainer = document.getElementById(`carddescVariableContainer${cardCount}`);
                        if (descContainer) {
                            card.descVariables.forEach(varObj => {
                                Object.entries(varObj).forEach(([key, value]) => {
                                    const varNum = parseInt(key.match(/\d+/)?.[0] || "0");
                                    if (!isNaN(varNum) && value) {
                                        const input = createVariableInput(varNum, value, `cardDescVar${cardCount}_${varNum}`);
                                        descContainer.appendChild(input);
                                    }
                                });
                            });
                        }
                    }

                    // Add suggestion buttons
                    if (Array.isArray(card.suggestions) && card.suggestions.length > 0) {
                        const suggContainer = document.getElementById(`suggCardContainer${cardCount}`);
                        const noActions = document.getElementById(`noActionsCard${cardCount}`);

                        if (suggContainer && noActions) {
                            noActions.classList.add("d-none");

                            let suggestionCount = 0;
                            let uniqueId = 0;

                            card.suggestions.forEach((button) => {
                                if (suggestionCount >= 3) return;

                                suggestionCount++;
                                uniqueId++;
                                const suggestionId = `suggestion-${cardCount}-${uniqueId}`;
                                const type = button.actionType;
                                const label = button.text || "";
                                const postback = button.postback || "";
                                const url = button.url || "";
                                const phone = button.phone || "";

                                const newSuggestion = document.createElement("div");
                                newSuggestion.className = "position-relative suggestion-form border rounded p-3 mt-2 m-3";
                                newSuggestion.id = suggestionId;
                                newSuggestion.setAttribute("data-id", uniqueId);

                                newSuggestion.innerHTML = `
                                <button type="button" class="btn btn-sm btn-outline-danger position-absolute top-0 end-0 deleteSuggestion" data-card="${cardCount}" data-id="${uniqueId}">
                                    <i class="fa fa-trash-can"></i>
                                </button>
                                <div class="row mb-3 d-flex align-items-center gap-3">
                                    <div class="d-flex gap-3 flex-grow-1 align-items-start">
                                        <div class="col-md-3">
                                            <label class="form-label d-block text-start">Type of Action</label>
                                            <select class="form-control form-select actionSelect" id="actionSelect-${cardCount}-${uniqueId}">
                                                <option value="" disabled>Select Action</option>
                                                <option value="Reply">Reply</option>
                                                <option value="OpenUrl">URL Action</option>
                                                <option value="Dial">Dialer Action</option>
                                            </select>
                                        </div>
                                        <div class="d-flex gap-3 flex-grow-1 actionContent">
                                            <div class="replyDiv action-div d-none d-flex gap-3">
                                                <div class="col-md-6">
                                                    <span class="text-muted float-end" id="replyCount-${cardCount}-${uniqueId}">0/25</span>
                                                    <label class="form-label d-block text-start">Suggestion Text</label>
                                                    <input class="form-control" id="replyText-${cardCount}-${uniqueId}" type="text" maxlength="25" />
                                                </div>
                                                <div class="col-md-5">
                                                    <label class="form-label d-block text-start">Suggestion Postback</label>
                                                    <input class="form-control" id="replyPostback-${cardCount}-${uniqueId}" type="text" readonly />
                                                </div>
                                            </div>
                                            <div class="urlDiv action-div d-none d-flex gap-3">
                                                <div class="col-md-3">
                                                    <span class="text-muted float-end" id="urlCount-${cardCount}-${uniqueId}">0/25</span>
                                                    <label class="form-label d-block text-start">Suggestion Text</label>
                                                    <input class="form-control" id="urlText-${cardCount}-${uniqueId}" type="text" maxlength="25" />
                                                </div>
                                                <div class="col-md-4">
                                                    <label class="form-label d-block text-start">Suggestion Postback</label>
                                                    <input class="form-control" id="urlPostback-${cardCount}-${uniqueId}" type="text" readonly />
                                                </div>
                                                <div class="col-md-4 position-relative">
                                                    <span class="text-muted float-end" id="urlCharCount-${cardCount}-${uniqueId}">0/2048</span>
                                                    <label class="form-label d-block text-start">Enter URL</label>
                                                    <input type="text" class="form-control" id="urlInput-${cardCount}-${uniqueId}">
                                                    <div class="text-danger small mt-1" id="urlError-${cardCount}-${uniqueId}"></div>
                                                </div>
                                            </div>
                                            <div class="dialerDiv action-div d-none d-flex gap-3">
                                                <div class="col-md-3">
                                                    <span class="text-muted float-end" id="dialerCount-${cardCount}-${uniqueId}">0/25</span>
                                                    <label class="form-label d-block text-start">Suggestion Text</label>
                                                    <input class="form-control" id="dialerText-${cardCount}-${uniqueId}" type="text" maxlength="25" />
                                                </div>
                                                <div class="col-md-4">
                                                    <label class="form-label d-block text-start">Suggestion Postback</label>
                                                    <input class="form-control" id="dialerPostback-${cardCount}-${uniqueId}" type="text" readonly />
                                                </div>
                                                <div class="col-md-4 position-relative">
                                                    <label class="form-label d-block text-start">Phone Number</label>
                                                    <input type="tel" class="form-control" id="phone-${cardCount}-${uniqueId}">
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            `;

                                // Set action type and show appropriate div
                                const actionSelect = newSuggestion.querySelector(`#actionSelect-${cardCount}-${uniqueId}`);
                                if (actionSelect) {
                                    actionSelect.value = type;
                                    const replyDiv = newSuggestion.querySelector(".replyDiv");
                                    const urlDiv = newSuggestion.querySelector(".urlDiv");
                                    const dialerDiv = newSuggestion.querySelector(".dialerDiv");

                                    if (type === "Reply") {
                                        replyDiv.classList.remove("d-none");
                                        newSuggestion.querySelector(`#replyText-${cardCount}-${uniqueId}`).value = label;
                                        newSuggestion.querySelector(`#replyPostback-${cardCount}-${uniqueId}`).value = postback;
                                    } else if (type === "OpenUrl") {
                                        urlDiv.classList.remove("d-none");
                                        newSuggestion.querySelector(`#urlText-${cardCount}-${uniqueId}`).value = label;
                                        newSuggestion.querySelector(`#urlPostback-${cardCount}-${uniqueId}`).value = postback;
                                        newSuggestion.querySelector(`#urlInput-${cardCount}-${uniqueId}`).value = url;
                                    } else if (type === "Dial") {
                                        dialerDiv.classList.remove("d-none");
                                        newSuggestion.querySelector(`#dialerText-${cardCount}-${uniqueId}`).value = label;
                                        newSuggestion.querySelector(`#dialerPostback-${cardCount}-${uniqueId}`).value = postback;
                                        newSuggestion.querySelector(`#phone-${cardCount}-${uniqueId}`).value = phone;
                                    }
                                }

                                suggContainer.appendChild(newSuggestion);
                            });
                        }
                    }

                    // Push to history
                    cardHistory.push(cardId);
                });

                // Show last card
                if (cardCount > 0) {
                    activeCard = `card${cardCount}`;
                    cardHistory.forEach(id => {
                        const card = document.getElementById(id);
                        if (card) card.style.display = 'none';
                    });
                    const active = document.getElementById(activeCard);
                    if (active) active.style.display = 'block';
                    updateHeader();
                }
            }
        } catch (err) {
            console.error("Error loading cards from model:", err);
        }
    }
}
function createVariableInput(variableNumber, value, inputId) {
    let wrapper = document.createElement("div");
    wrapper.className = "mt-2";

    let input = document.createElement("input");
    input.type = "text";
    input.className = "form-control";
    input.placeholder = `Enter value for Variable Name {{${variableNumber}}}`;
    input.id = inputId;
    input.dataset.variable = `{{${variableNumber}}}`;
    input.value = value || "";

    let errorSpan = document.createElement("div");
    errorSpan.className = "text-danger small mt-1";

    input.addEventListener("input", function () {
        const inputValue = input.value.trim();
        if (inputValue.length < 2) {
            errorSpan.textContent = "Minimum 2 characters required.";
        } else if (!/^[A-Za-z0-9_]+$/.test(inputValue)) {
            errorSpan.textContent = "Only letters, numbers, and underscore (_) allowed. No special characters.";
        } else if (/^\d+$/.test(inputValue)) {
            errorSpan.textContent = "Only numbers are not allowed.";
        } else {
            errorSpan.textContent = "";
        }
    });

    wrapper.appendChild(input);
    wrapper.appendChild(errorSpan);

    return wrapper;
}
document.getElementById('addCardBtn').addEventListener('click', function () {
    const currentCardCount = document.querySelectorAll('.cards').length;
    if (currentCardCount < maxCards) {
        createCard();               // Add fresh empty card only
        updateRichCardPreview();   // Update preview
    } else {
        alert("Maximum 10 cards allowed.");
    }
});

//ratio and resolution change in cards 
document.addEventListener("DOMContentLoaded", function () {
    const templateTypeEl = document.getElementById("TemplateType");
    const mediaSizeEl = document.getElementById("MediaSize");

    function updateValidationNote(cardCount) {
        const noteMedium = document.getElementById(`validationNote${cardCount}`);
        const noteSmall = document.getElementById(`validationsmallNote${cardCount}`);

        if (!noteMedium || !noteSmall) return;

        noteMedium.style.display = "none";
        noteSmall.style.display = "none";

        if (templateTypeEl.value === "2") {
            if (mediaSizeEl.value === "1") {
                noteMedium.style.display = "inline";
            } else if (mediaSizeEl.value === "2") {
                noteSmall.style.display = "inline";
            }
        }
    }
    function updateAllCards() {
        document.querySelectorAll("[id^='validationNote']").forEach(el => {
            const cardCount = el.id.replace("validationNote", "");
            updateValidationNote(cardCount);
        });
    }
    updateAllCards();

    templateTypeEl.addEventListener("change", updateAllCards);
    mediaSizeEl.addEventListener("change", updateAllCards);
});

document.getElementById("TemplateType").addEventListener("change", function () {
    const newTemplate = this.value;

    // Reset all cards when TemplateType changes
    for (let cardCount in croppers) {
        if (croppers.hasOwnProperty(cardCount)) {
            resetMedia(cardCount);
        }
    }

    // Optional: If you want modal to auto-close when type changes
    document.querySelectorAll("[id^='customModal']").forEach(modal => {
        modal.style.display = "none";
    });

    console.log("TemplateType changed to:", newTemplate);
});

function createCard() {
    cardCount++;
    let cardId = `card${cardCount}`;
    let cardDiv = document.createElement("div");
    cardDiv.className = "cards";
    cardDiv.id = cardId;

    let uniqueId = `unique-${cardCount}`;

    let cardContent = `
    <div class="col-md-12 mb-3">
    <label class="form-label">Image/Video</label>
			<div style="display: flex; align-items: center; gap: 10px;">
				<input id="MediaUploadInput${cardCount}" class="form-control" type="file" accept="image/jpeg, image/png, image/jpg, video/mp4, video/webm, video/ogg" required>
		    </div>
            <span id="validationNote${cardCount}" style="font-size: 0.875rem; color: darkblue;">
                [Allowed: Images up to 2MB (4:3 aspect ratio, 1440x1080px), Videos up to 10MB.]
            </span>
            <span id="validationsmallNote${cardCount}" style="font-size: 0.875rem; color: darkblue; display: none;">
                [Allowed: Images up to 2MB (5:4 aspect ratio, 960x720px), Videos up to 10MB.]
            </span>

        <span id="fileError${cardCount}" style="color: red; display: none;"></span>
	    <input type="hidden" id="filepath${cardCount}" name="filepath" value="@Model.FilePath" />
    </div>
    <div class="mb-3" style="display: none;">
		<label class="form-label">Video Thumbnail</label>
		<input id="thumbnailimage${cardCount}" class="form-control" type="file" accept="image/jpeg, image/png, image/jpg">
	</div>
<div id="customModal${cardCount}" class="modal" style="display: none;">
    <div class="modal-content">
        <div class="modal-header">
            <span class="modal-title">Media Editor</span>
             <!-- Color Picker -->
            <div class="color-picker-container" style="margin-bottom: 10px; display: flex; align-items: center; gap: 10px;">
                <label for="bgcardColorPicker${cardCount}" style="font-weight: bold;">Background color:</label>
                <input type="color" id="bgcardColorPicker${cardCount}" value="#FFFFFF">
            </div>
            <span class="close" id="closeModal${cardCount}">&times;</span>
        </div>
        <div class="modal-body">

            <div class="media-container">
                <img id="cropperImage${cardCount}" style="max-width: 100%; display: none;">
                <video id="videoPlayer${cardCount}" controls style="max-width: 100%; display: none;"></video>
            </div>
        </div>
        <div class="modal-footer">
            <button type="button" class="btnn" id="rotateLeft${cardCount}">↺</button>
            <button type="button" class="btnn" id="rotateRight${cardCount}">↻</button>
            <button type="button" class="btnn" id="flipHorizontal${cardCount}">⇆</button>
            <button type="button" class="btnn" id="flipVertical${cardCount}">⇅</button>
            <button type="button" class="btnn" id="zoomIn${cardCount}">+</button>
            <button type="button" class="btnn" id="zoomOut${cardCount}">-</button>
            <button type="button" class="btnn" id="refreshMedia${cardCount}">⟳</button>
            <button type="button" class="btn apply" id="applyCrop${cardCount}">Apply</button>
        </div>
    </div>
</div>

    <div class="col-md-12 mb-3">
        <label class="form-label">Card Title</label>
        <span id="charCount${cardCount}" class="text-muted float-end">0/40</span>
        <div class="mb-3">
            <textarea class="form-control text-area" id="textcard${cardCount}" rows="2" maxlength="40" required placeholder="Card ${cardCount}"></textarea>
        </div>
        <div class="text-end">
            <button type="button" class="btn btn-sm btn-outline-primary" id="addVariable${cardCount}">+ Add Variable</button>
            <button type="button" class="btn btn-sm btn-outline-secondary emojiBtn" id="emojiBtnTitle${cardCount}" data-target="textcard${cardCount}">😀</button>
        </div>
        <div class="cardvariableContainer mt-2" id="cardvariableContainer${cardCount}"></div>
        <div class="emojiPickerContainer" id="emojiPickerTitle${cardCount}" style="display: none; position: absolute; z-index: 1000;"></div>
    </div>
    <div class="col-md-12 mb-3">
        <label class="form-label">Card Description</label>
        <span id="descCharCount${cardCount}" class="text-muted float-end">0/118</span>
        <div class="mb-3">
            <textarea class="form-control text-area" id="CardDescription${cardCount}" rows="3" maxlength="118" required placeholder="Description for Card ${cardCount}"></textarea>
        </div>
        <div class="text-end">
            <button type="button" class="btn btn-sm btn-outline-primary" id="addVar${cardCount}">+ Add Variable</button>
            <button type="button" class="btn btn-sm btn-outline-secondary emojiBtn" id="emojiBtnDesc${cardCount}" data-target="CardDescription${cardCount}">😀</button>
        </div>
        <div class="carddescVariableContainer mt-2" id="carddescVariableContainer${cardCount}"></div>
        <div class="emojiPickerContainer" id="emojiPickerDesc${cardCount}" style="display: none; position: absolute; z-index: 1000;"></div>
    </div>
    <div class="container col-md-12">
        <div class="custom-card">
            <div class="d-flex justify-content-between align-items-center">
                <h6 class="text-primary">Suggested Action/Reply Button</h6>
                <button type="button" class="btn btn-sm btn-outline-primary" id="addBtn${cardCount}">+ Add Suggestion</button>
            </div>
            <hr style="margin:6px;">
            <div class="text-center py-3 border rounded" id="suggCardContainer${cardCount}">
                <p class="mb-0" id="noActionsCard${cardCount}">There are no suggested actions yet</p>
            </div>
            <div class="d-flex justify-content-center mt-3 gap-3">
                <button type="button" class="btn btn-sm btn-outline-primary" id="cancelSuggCard${cardCount}">Cancel</button>
            </div>
        </div>
    </div>`;

    cardDiv.innerHTML = cardContent;
    document.getElementById("mainCard").appendChild(cardDiv);
    showCard(cardId);
    setupCardSuggestionFunctionality(cardCount);
    setupVariableFunctionality(cardCount);
    setupDescriptionVariableFunctionality(cardCount);
    setupCardEventListeners(cardCount);

    //cards suggestion btn
    function setupCardSuggestionFunctionality(cardCount) {
        const addSuggestionBtn = document.getElementById(`addBtn${cardCount}`);
        const suggestionContainer = document.getElementById(`suggCardContainer${cardCount}`);
        const noActionsText = document.getElementById(`noActionsCard${cardCount}`);
        const cancelSuggestionBtn = document.getElementById(`cancelSuggCard${cardCount}`);

        let suggestionCount = 0;
        const maxSuggestions = 3;
        let uniqueId = 0;

        if (!addSuggestionBtn || !suggestionContainer || !cancelSuggestionBtn) {
            console.error(`Error: Elements not found for Card ID: ${cardCount}`);
            return;
        }

        function addSuggestionForm(suggestionData = null) {
            if (suggestionCount >= maxSuggestions) {
                alert("You can add only up to 3 suggestions.");
                return;
            }

            suggestionCount++;
            uniqueId++;
            noActionsText.classList.add("d-none");

            const suggestionId = `suggestion-${cardCount}-${uniqueId}`;

            const newSuggestion = document.createElement("div");
            newSuggestion.className = "position-relative suggestion-form border rounded p-3 mt-2 m-3";
            newSuggestion.id = suggestionId;
            newSuggestion.setAttribute("data-id", uniqueId);

            newSuggestion.innerHTML = `
            <button type="button" class="btn btn-sm btn-outline-danger position-absolute top-0 end-0 deleteSuggestion" data-card="${cardCount}" data-id="${uniqueId}">
                <i class="fa fa-trash-can"></i>
            </button>
            <div class="row mb-3 d-flex align-items-center gap-3">
                <div class="d-flex gap-3 flex-grow-1 align-items-start">
                    <div class="col-md-3">
                        <label class="form-label d-block text-start">Type of Action</label>
                        <select class="form-control form-select actionSelect" id="actionSelect-${cardCount}-${uniqueId}">
                            <option value="" selected disabled>Select Action</option>
                            <option value="Reply">Reply</option>
                            <option value="OpenUrl">URL Action</option>
                            <option value="Dial">Dialer Action</option>
                        </select>
                    </div>
                    <div class="d-flex gap-3 flex-grow-1 actionContent">
                        <!-- Reply Section -->
                        <div class="replyDiv action-div d-none d-flex gap-3">
                            <div class="col-md-6">
                                <span class="text-muted float-end" id="replyCount-${cardCount}-${uniqueId}">0/25</span>
                                <label class="form-label d-block text-start">Suggestion Text</label>
                                <input class="form-control" id="replyText-${cardCount}-${uniqueId}" placeholder="Enter Display Text" type="text" maxlength="25" />
                            </div>
                            <div class="col-md-5">
                                <label class="form-label d-block text-start">Suggestion Postback</label>
                                <input class="form-control" id="replyPostback-${cardCount}-${uniqueId}" placeholder="MESSAGED" type="text" readonly />
                            </div>
                        </div>
                        <!-- URL Section -->
                        <div class="urlDiv action-div d-none d-flex gap-3">
                            <div class="col-md-3">
                                <span class="text-muted float-end" id="urlCount-${cardCount}-${uniqueId}">0/25</span>
                                <label class="form-label d-block text-start">Suggestion Text</label>
                                <input class="form-control" id="urlText-${cardCount}-${uniqueId}" placeholder="Enter Display Text" type="text" maxlength="25" />
                            </div>
                            <div class="col-md-4">
                                <label class="form-label d-block text-start">Suggestion Postback</label>
                                <input class="form-control" id="urlPostback-${cardCount}-${uniqueId}" placeholder="VISITED" type="text" readonly />
                            </div>
                            <div class="col-md-4 position-relative">
                                <span class="text-muted float-end" id="urlCharCount-${cardCount}-${uniqueId}">0/2048</span>
                                <label class="form-label d-block text-start">Enter URL</label>
                                <input type="text" class="form-control" id="urlInput-${cardCount}-${uniqueId}" placeholder="Enter URL">
                                <div class="text-danger small mt-1" id="urlError-${cardCount}-${uniqueId}"></div>
                            </div>
                        </div>
                        <!-- Dialer Section -->
                        <div class="dialerDiv action-div d-none d-flex gap-3">
                            <div class="col-md-3">
                                <span class="text-muted float-end" id="dialerCount-${cardCount}-${uniqueId}">0/25</span>
                                <label class="form-label d-block text-start">Suggestion Text</label>
                                <input class="form-control" id="dialerText-${cardCount}-${uniqueId}" placeholder="Enter Display Text" type="text" maxlength="25" />
                            </div>
                            <div class="col-md-4">
                                <label class="form-label d-block text-start">Suggestion Postback</label>
                                <input class="form-control" id="dialerPostback-${cardCount}-${uniqueId}" placeholder="CALLED" type="text" readonly />
                            </div>
                            <div class="col-md-4 position-relative">
                                <label class="form-label d-block text-start">Phone Number</label>
                                <input type="tel" class="form-control" id="phone-${cardCount}-${uniqueId}" placeholder="Enter phone number">
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        `;

            suggestionContainer.appendChild(newSuggestion);

            // Reply counter
            const replyTextInput = newSuggestion.querySelector(`#replyText-${cardCount}-${uniqueId}`);
            const replyTextCounter = newSuggestion.querySelector(`#replyCount-${cardCount}-${uniqueId}`);
            replyTextInput.addEventListener("input", () => {
                replyTextCounter.textContent = `${replyTextInput.value.length}/25`;
            });

            // URL Display Text counter
            const urlTextInput = newSuggestion.querySelector(`#urlText-${cardCount}-${uniqueId}`);
            const urlTextCounter = newSuggestion.querySelector(`#urlCount-${cardCount}-${uniqueId}`);
            urlTextInput.addEventListener("input", () => {
                urlTextCounter.textContent = `${urlTextInput.value.length}/25`;
            });

            // Helper functions
            function cleanURLInput(value) {
                return value.trim();
            }

            function isValidURLFormat(value) {
                return /^(https?:\/\/)[^\s$.?#].[^\s]*$/.test(value);
            }

            // URL Input validation
            const urlInput = newSuggestion.querySelector(`#urlInput-${cardCount}-${uniqueId}`);
            const urlCharCounter = newSuggestion.querySelector(`#urlCharCount-${cardCount}-${uniqueId}`);
            const urlError = newSuggestion.querySelector(`#urlError-${cardCount}-${uniqueId}`);

            const maxLength = 2048;

            urlInput.addEventListener("input", () => {
                let cleanedValue = cleanURLInput(urlInput.value);

                if (cleanedValue.length > maxLength) {
                    cleanedValue = cleanedValue.substring(0, maxLength);
                }

                urlInput.value = cleanedValue;

                if (urlCharCounter) {
                    urlCharCounter.textContent = `${cleanedValue.length}/${maxLength}`;
                }

                const isValid = isValidURLFormat(cleanedValue);
                if (isValid || cleanedValue === "") {
                    urlError.textContent = "";
                    urlInput.classList.remove("is-invalid");
                }
            });

            urlInput.addEventListener("blur", () => {
                const cleanedValue = cleanURLInput(urlInput.value);
                urlInput.value = cleanedValue;

                const isValid = isValidURLFormat(cleanedValue);

                if (cleanedValue !== "" && !isValid) {
                    urlError.textContent = "Please enter a valid URL starting with http:// or https://";
                    urlInput.classList.add("is-invalid");
                } else {
                    urlError.textContent = "";
                    urlInput.classList.remove("is-invalid");
                }
            });

            // Dialer counter
            const dialerTextInput = newSuggestion.querySelector(`#dialerText-${cardCount}-${uniqueId}`);
            const dialerTextCounter = newSuggestion.querySelector(`#dialerCount-${cardCount}-${uniqueId}`);
            dialerTextInput.addEventListener("input", () => {
                dialerTextCounter.textContent = `${dialerTextInput.value.length}/25`;
            });

            // Initialize phone input
            initializePhoneInput(`${cardCount}-${uniqueId}`);

            // Action select change handler
            const actionSelect = newSuggestion.querySelector(`#actionSelect-${cardCount}-${uniqueId}`);
            actionSelect.addEventListener("change", function () {
                toggleDivs(newSuggestion, actionSelect.value);
            });

            return newSuggestion;
        }

        function initializePhoneInput(id) {
            setTimeout(() => {
                let phoneInput = document.querySelector(`#phone-${id}`);
                if (phoneInput) {
                    let iti = window.intlTelInput(phoneInput, {
                        initialCountry: "in",
                        preferredCountries: ["us", "gb", "in"],
                        separateDialCode: false,
                        utilsScript: "https://cdnjs.cloudflare.com/ajax/libs/intl-tel-input/17.0.8/js/utils.js"
                    });

                    let flagContainer = phoneInput.parentElement.querySelector('.iti__flag-container');
                    if (flagContainer) {
                        phoneInput.style.paddingLeft = "50px";
                        let flagButton = document.createElement("button");
                        flagButton.setAttribute("type", "button");
                        flagButton.classList.add("btn", "btn-outline-secondary", "border-0", "position-absolute", "start-0");
                        flagButton.style.height = "100%";
                        flagButton.style.width = "40px";
                        flagButton.style.background = "transparent";

                        flagButton.addEventListener("click", () => {
                            flagContainer.click();
                        });

                        phoneInput.parentElement.prepend(flagButton);
                    }

                    // Set initial dial code without space
                    let initialCountryData = iti.getSelectedCountryData();
                    phoneInput.value = `+${initialCountryData.dialCode}`;

                    // Handle country change
                    phoneInput.addEventListener("countrychange", function () {
                        let countryData = iti.getSelectedCountryData();
                        phoneInput.value = `+${countryData.dialCode}`;
                    });

                    // Prevent space being typed directly after country code
                    phoneInput.addEventListener("input", function () {
                        // Remove all spaces from input
                        phoneInput.value = phoneInput.value.replace(/\s+/g, "");
                    });
                }
            }, 100);
        }

        function toggleDivs(container, selectedValue) {
            const replyDiv = container.querySelector(".replyDiv");
            const urlDiv = container.querySelector(".urlDiv");
            const dialerDiv = container.querySelector(".dialerDiv");

            replyDiv.classList.add("d-none");
            urlDiv.classList.add("d-none");
            dialerDiv.classList.add("d-none");

            if (selectedValue === "Reply") replyDiv.classList.remove("d-none");
            else if (selectedValue === "OpenUrl") urlDiv.classList.remove("d-none");
            else if (selectedValue === "Dial") dialerDiv.classList.remove("d-none");
        }

        addSuggestionBtn.addEventListener("click", addSuggestionForm);

        suggestionContainer.addEventListener("click", (event) => {
            const deleteBtn = event.target.closest(".deleteSuggestion");
            if (deleteBtn) {
                const suggestionToRemove = deleteBtn.closest(".suggestion-form");
                if (suggestionToRemove) {
                    suggestionToRemove.remove();
                    suggestionCount--;
                }
                if (suggestionCount === 0) {
                    noActionsText.classList.remove("d-none");
                }
            }
        });

        cancelSuggestionBtn.addEventListener("click", () => {
            suggestionContainer.querySelectorAll(".suggestion-form").forEach(el => el.remove());
            suggestionCount = 0;
            noActionsText.classList.remove("d-none");
        });
    }

    //card title add var
    function setupVariableFunctionality(cardIndex) {
        let titleTextarea = document.getElementById(`textcard${cardIndex}`);
        let titleCharCount = document.getElementById(`charCount${cardIndex}`);
        let addVarButton = document.getElementById(`addVariable${cardIndex}`);
        let cardvariableContainer = document.getElementById(`cardvariableContainer${cardIndex}`);

        let maxTitleLength = 40;
        let usedVariables = new Set();
        let variableValues = new Map();
        let removedVariables = [];

        function updateCharCount() {
            titleCharCount.textContent = `${titleTextarea.value.length}/${maxTitleLength}`;
        }

        function getNextVariableNumber() {
            let allUsed = new Set([
                ...Array.from(usedVariables),
                ...Array.from(variableValues.keys())
            ]);
            let max = allUsed.size > 0 ? Math.max(...allUsed) : 0;
            return max + 1;
        }

        function addVariable() {
            let cursorPos = titleTextarea.selectionStart;
            let textBefore = titleTextarea.value.substring(0, cursorPos);
            let textAfter = titleTextarea.value.substring(cursorPos);
            let variableNumber = getNextVariableNumber();
            let variable = `{{${variableNumber}}}`;

            if (titleTextarea.value.length + variable.length <= maxTitleLength) {
                titleTextarea.value = textBefore + variable + textAfter;
                titleTextarea.focus();
                titleTextarea.selectionStart = titleTextarea.selectionEnd = cursorPos + variable.length;
                updateCharCount();
                usedVariables.add(variableNumber);
                variableValues.set(variableNumber, "");
                addVariableField(variableNumber);
            }
        }
        function addVariableField(variableNumber, initialValue = "") {
            if (!document.getElementById(`variableField${cardIndex}_${variableNumber}`)) {
                let wrapper = document.createElement("div");
                wrapper.className = "mt-2";

                let newField = document.createElement("input");
                newField.type = "text";
                newField.className = "form-control";
                newField.placeholder = `Enter value for Variable Name {{${variableNumber}}}`;
                newField.id = `variableField${cardIndex}_${variableNumber}`;
                newField.dataset.variable = `{{${variableNumber}}}`;
                newField.value = initialValue;

                let errorSpan = document.createElement("div");
                errorSpan.className = "text-danger small mt-1";

                newField.addEventListener("input", function () {
                    const value = newField.value.trim();

                    if (!value) {
                        errorSpan.textContent = "This field is required.";
                    } else if (value.length < 2) {
                        errorSpan.textContent = "Minimum 2 characters required.";
                    } else if (!/^[A-Za-z0-9_]+$/.test(value)) {
                        errorSpan.textContent = "Only letters, numbers, and underscore (_) allowed. No special characters.";
                    } else if (/^\d+$/.test(value)) {
                        errorSpan.textContent = "Only numbers are not allowed.";
                    } else {
                        errorSpan.textContent = "";
                    }
                });

                newField.addEventListener("blur", function () {
                    const trimmedValue = newField.value.trim();

                    if (!trimmedValue) {
                        errorSpan.textContent = "This field is required.";
                        newField.value = "";
                        return;
                    }

                    if (
                        trimmedValue.length >= 2 &&
                        /^[A-Za-z0-9_]+$/.test(trimmedValue) &&
                        !/^\d+$/.test(trimmedValue) &&
                        isValueUnique(variableNumber, trimmedValue)
                    ) {
                        variableValues.set(variableNumber, trimmedValue);
                        updateTextareaValue();
                        errorSpan.textContent = "";
                    } else {
                        if (!isValueUnique(variableNumber, trimmedValue)) {
                            errorSpan.textContent = "Duplicate value is not allowed.";
                        }
                        newField.value = "";
                    }
                });

                wrapper.appendChild(newField);
                wrapper.appendChild(errorSpan);
                cardvariableContainer.appendChild(wrapper);

                // ✅ Always trigger initial validation
                newField.dispatchEvent(new Event("input"));
            }
        }

        function isValueUnique(variableNumber, value) {
            if (value === "") return true;
            for (let [key, val] of variableValues) {
                if (key !== variableNumber && val === value) {
                    return false;
                }
            }
            return true;
        }
        function updateTextareaValue() {
            let updatedText = titleTextarea.value;
            variableValues.forEach((value, key) => {
                let variablePattern = new RegExp(`{{${key}}}`, "g");
                updatedText = updatedText.replace(variablePattern, value || `{{${key}}}`);
            });
            titleTextarea.value = updatedText;
            updateCharCount();
            checkAndRemoveFields();
        }

        function checkAndRemoveFields() {
            let fields = cardvariableContainer.querySelectorAll(`input[data-variable]`);
            fields.forEach(field => {
                let variable = field.dataset.variable;
                let variableNumber = parseInt(variable.match(/\d+/)[0], 10);
                if (!titleTextarea.value.includes(variable)) {
                    field.parentElement.remove();  // Remove wrapper div
                    usedVariables.delete(variableNumber);
                    variableValues.delete(variableNumber);
                    removedVariables.push(variableNumber);
                    removedVariables.sort((a, b) => a - b);
                }
            });

            if (cardvariableContainer.querySelectorAll(`input`).length === 0) {
                cardvariableContainer.innerHTML = "";
            }
            reindexVariables();
        }
        function checkAndGenerateFields() {
            const variableRegex = /{{(\d+)}}/g;
            let match;
            let foundVariables = new Set();

            while ((match = variableRegex.exec(titleTextarea.value)) !== null) {
                let variableNumber = parseInt(match[1], 10);
                foundVariables.add(variableNumber);
                if (!usedVariables.has(variableNumber)) {
                    usedVariables.add(variableNumber);
                    addVariableField(variableNumber);
                }
            }

            usedVariables.forEach(variableNumber => {
                if (!foundVariables.has(variableNumber)) {
                    usedVariables.delete(variableNumber);
                }
            });
        }
        function reindexVariables() {
            let currentVariables = Array.from(usedVariables).sort((a, b) => a - b);
            let newText = titleTextarea.value;
            let newVariableValues = new Map();
            let newUsedVariables = new Set();

            if (currentVariables.length > 0) {
                cardvariableContainer.innerHTML = "";

                let replacements = {};
                currentVariables.forEach((oldVarNum, index) => {
                    let newVarNum = index + 1;
                    if (oldVarNum !== newVarNum) {
                        replacements[`{{${oldVarNum}}}`] = `{{${newVarNum}}}`;
                    }
                });

                Object.keys(replacements).forEach(oldVar => {
                    let regex = new RegExp(oldVar.replace(/[{}]/g, '\\$&'), "g");
                    newText = newText.replace(regex, replacements[oldVar]);
                });

                currentVariables.forEach((oldVarNum, index) => {
                    let newVarNum = index + 1;
                    let value = variableValues.get(oldVarNum);
                    newVariableValues.set(newVarNum, value);
                    addVariableField(newVarNum, value);
                    newUsedVariables.add(newVarNum);
                });

                titleTextarea.value = newText;
                variableValues = newVariableValues;
                usedVariables = newUsedVariables;
                updateCharCount();
            }
        }
        addVarButton.addEventListener("click", addVariable);
        titleTextarea.addEventListener("input", function () {
            checkAndGenerateFields();
            checkAndRemoveFields();
        });

        checkAndGenerateFields();
        updateCharCount();
    }

    //card description add var
    function setupDescriptionVariableFunctionality(cardIndex) {
        let descTextarea = document.getElementById(`CardDescription${cardIndex}`);
        let descCharCount = document.getElementById(`descCharCount${cardIndex}`);
        let addVarButton = document.getElementById(`addVar${cardIndex}`);
        let variableContainer = document.getElementById(`carddescVariableContainer${cardIndex}`);

        let usedVariables = new Set();
        let variableValues = new Map();
        let removedVariables = [];
        let maxLength = 118;

        function updateCharCount() {
            descCharCount.textContent = `${descTextarea.value.length}/${maxLength}`;
        }

        function getNextVariableNumber() {
            let allUsed = new Set([...usedVariables, ...variableValues.keys()]);
            let max = allUsed.size > 0 ? Math.max(...allUsed) : 0;
            return removedVariables.length > 0 ? removedVariables.shift() : max + 1;
        }

        function addVariable() {
            let cursorPos = descTextarea.selectionStart;
            let textBefore = descTextarea.value.substring(0, cursorPos);
            let textAfter = descTextarea.value.substring(cursorPos);
            let variableNumber = getNextVariableNumber();
            let variable = `{{${variableNumber}}}`;

            if (descTextarea.value.length + variable.length <= maxLength) {
                descTextarea.value = textBefore + variable + textAfter;
                descTextarea.focus();
                descTextarea.selectionStart = descTextarea.selectionEnd = cursorPos + variable.length;
                updateCharCount();
                usedVariables.add(variableNumber);
                variableValues.set(variableNumber, "");
                addVariableField(variableNumber);
            }
        }

        function addVariableField(variableNumber, initialValue = "") {
            if (!variableContainer) {
                // Optional: dynamically create container if missing
                variableContainer = document.createElement("div");
                variableContainer.id = `carddescVariableContainer${cardIndex}`;
                descTextarea.parentElement.appendChild(variableContainer);
            }

            if (!document.getElementById(`descVariableField${cardIndex}_${variableNumber}`)) {
                let wrapper = document.createElement("div");
                wrapper.className = "mt-2";

                let newField = document.createElement("input");
                newField.type = "text";
                newField.className = "form-control";
                newField.placeholder = `Enter value for Variable Name {{${variableNumber}}}`;
                newField.id = `descVariableField${cardIndex}_${variableNumber}`;
                newField.dataset.variable = `{{${variableNumber}}}`;
                newField.value = initialValue;

                let errorSpan = document.createElement("div");
                errorSpan.className = "text-danger small mt-1";

                newField.addEventListener("input", function () {
                    const value = newField.value.trim();

                    if (!value) {
                        errorSpan.textContent = "This field is required.";
                    } else if (value.length < 2) {
                        errorSpan.textContent = "Minimum 2 characters required.";
                    } else if (!/^[A-Za-z0-9_]+$/.test(value)) {
                        errorSpan.textContent = "Only letters, numbers, and underscore (_) allowed.";
                    } else if (/^\d+$/.test(value)) {
                        errorSpan.textContent = "Only numbers are not allowed.";
                    } else {
                        errorSpan.textContent = "";
                    }
                });

                newField.addEventListener("blur", function () {
                    let trimmedValue = newField.value.trim();

                    if (!trimmedValue) {
                        errorSpan.textContent = "This field is required.";
                        newField.value = "";
                        return;
                    }

                    if (
                        trimmedValue.length >= 2 &&
                        /^[A-Za-z0-9_]+$/.test(trimmedValue) &&
                        !/^\d+$/.test(trimmedValue) &&
                        isValueUnique(variableNumber, trimmedValue)
                    ) {
                        variableValues.set(variableNumber, trimmedValue);
                        updateTextareaValue();
                        errorSpan.textContent = "";
                    } else {
                        if (!isValueUnique(variableNumber, trimmedValue)) {
                            errorSpan.textContent = "Duplicate value is not allowed.";
                        }
                        newField.value = "";
                    }
                });

                wrapper.appendChild(newField);
                wrapper.appendChild(errorSpan);
                variableContainer.appendChild(wrapper);

                // ✅ Immediate validation (even if empty)
                newField.dispatchEvent(new Event("input"));
            }
        }
        function isValueUnique(variableNumber, value) {
            return ![...variableValues.entries()].some(([key, val]) => key !== variableNumber && val === value);
        }

        function updateTextareaValue() {
            let updatedText = descTextarea.value;
            variableValues.forEach((value, key) => {
                let variablePattern = new RegExp(`{{${key}}}`, "g");
                updatedText = updatedText.replace(variablePattern, value || `{{${key}}}`);
            });
            descTextarea.value = updatedText;
            updateCharCount();
            checkAndRemoveFields();
        }

        function checkAndRemoveFields() {
            let fields = variableContainer.querySelectorAll("input[data-variable]");
            fields.forEach(field => {
                let variable = field.dataset.variable;
                let variableNumber = parseInt(variable.match(/\d+/)[0], 10);
                if (!descTextarea.value.includes(variable)) {
                    field.parentElement.remove(); // Remove wrapper div
                    usedVariables.delete(variableNumber);
                    variableValues.delete(variableNumber);
                    removedVariables.push(variableNumber);
                    removedVariables.sort((a, b) => a - b);
                }
            });

            if (!variableContainer.querySelectorAll("input").length) {
                variableContainer.innerHTML = "";
            }
            reindexVariables();
        }

        function checkAndGenerateFields() {
            const variableRegex = /{{(\d+)}}/g;
            let match;
            let foundVariables = new Set();

            while ((match = variableRegex.exec(descTextarea.value)) !== null) {
                let variableNumber = parseInt(match[1], 10);
                foundVariables.add(variableNumber);
                if (!usedVariables.has(variableNumber)) {
                    usedVariables.add(variableNumber);
                    addVariableField(variableNumber);
                }
            }

            usedVariables.forEach(variableNumber => {
                if (!foundVariables.has(variableNumber)) {
                    usedVariables.delete(variableNumber);
                }
            });
        }

        function reindexVariables() {
            let currentVariables = Array.from(usedVariables).sort((a, b) => a - b);
            let newText = descTextarea.value;
            let newVariableValues = new Map();
            let newUsedVariables = new Set();

            if (currentVariables.length > 0 && variableContainer) {
                variableContainer.innerHTML = "";
                let replacements = {};
                currentVariables.forEach((oldVarNum, index) => {
                    let newVarNum = index + 1;
                    if (oldVarNum !== newVarNum) {
                        replacements[`{{${oldVarNum}}}`] = `{{${newVarNum}}}`;
                    }
                });

                Object.keys(replacements).forEach(oldVar => {
                    let regex = new RegExp(oldVar.replace(/[{}]/g, '\\$&'), "g");
                    newText = newText.replace(regex, replacements[oldVar]);
                });

                currentVariables.forEach((oldVarNum, index) => {
                    let newVarNum = index + 1;
                    let value = variableValues.get(oldVarNum);
                    newVariableValues.set(newVarNum, value);
                    addVariableField(newVarNum, value);
                    newUsedVariables.add(newVarNum);
                });

                descTextarea.value = newText;
                variableValues = newVariableValues;
                usedVariables = newUsedVariables;
                updateCharCount();
            }
        }

        addVarButton.addEventListener("click", addVariable);
        descTextarea.addEventListener("input", function () {
            updateCharCount();
            checkAndGenerateFields();
            checkAndRemoveFields();
        });

        checkAndGenerateFields();
        updateCharCount();
    }

    let croppers = {}; // Object to store cropper instances for each card
    let isVideo = []; // Object to track if the media is video for each card
    function resetMedia(cardCount) {
        const image = document.getElementById(`cropperImage${cardCount}`);
        const video = document.getElementById(`videoPlayer${cardCount}`);

        // Check if cropper exists and destroy it
        if (croppers[cardCount]) {
            croppers[cardCount].destroy();
            delete croppers[cardCount];
        }

        // Reset image settings
        image.src = "";
        image.style.display = "none";

        // Reset video settings
        video.src = "";
        video.autoplay = false; // Ensure autoplay is disabled
        video.pause(); // Explicitly pause the video if it's playing
        video.currentTime = 0; // Reset video playback to the start
        video.style.display = "none";
        video.style.transform = "none";
        video.dataset.rotate = "0";
        video.dataset.scaleX = "1";
        video.dataset.scaleY = "1";
        video.dataset.scale = "1";
        isVideo[cardCount] = false;
    }
    function setupCardEventListeners(cardCount) {
        const mediaInput = document.getElementById(`MediaUploadInput${cardCount}`);
        const thumbnailInput = document.getElementById(`thumbnailimage${cardCount}`);
        const image = document.getElementById(`cropperImage${cardCount}`);
        const video = document.getElementById(`videoPlayer${cardCount}`);
        const modal = document.getElementById(`customModal${cardCount}`);
        const closeModal = document.getElementById(`closeModal${cardCount}`);
        const rotateLeftBtn = document.getElementById(`rotateLeft${cardCount}`);
        const rotateRightBtn = document.getElementById(`rotateRight${cardCount}`);
        const flipHorizontalBtn = document.getElementById(`flipHorizontal${cardCount}`);
        const flipVerticalBtn = document.getElementById(`flipVertical${cardCount}`);
        const zoomInBtn = document.getElementById(`zoomIn${cardCount}`);
        const zoomOutBtn = document.getElementById(`zoomOut${cardCount}`);
        const refreshMediaBtn = document.getElementById(`refreshMedia${cardCount}`);
        const applyCropBtn = document.getElementById(`applyCrop${cardCount}`);
        const mediaUploadBtn = document.getElementById(`mediaUploadBtn${cardCount}`);
        const bgcardColorPicker = document.getElementById(`bgcardColorPicker${cardCount}`);

        // Store color in a global or local variable
        window.bgColorForCard = window.bgColorForCard || {};
        window.bgColorForCard[cardCount] = "#FFFFFF";

        let colorChangeTimeout;

        bgcardColorPicker.addEventListener("input", function () {
            window.bgColorForCard[cardCount] = this.value;

            clearTimeout(colorChangeTimeout);
            colorChangeTimeout = setTimeout(() => {
                const file = mediaInput.files[0] || thumbnailInput.files[0];
                if (file && file.type.startsWith("image")) {
                    resetMedia(cardCount);
                    initializeCropper(file, cardCount);
                }
            }, 200); // waits 200ms after last movement
        });

        mediaInput.addEventListener("change", function (event) {
            handleMediaInputChange(event, cardCount);
        });

        thumbnailInput.addEventListener("change", function (event) {
            handleThumbnailInputChange(event, cardCount);
        });

        closeModal.addEventListener("click", function () {
            modal.style.display = "none";
            mediaInput.value = "";
            thumbnailInput.value = "";
            resetMedia(cardCount);
            //mediaUploadBtn.style.display = "none";
        });

        rotateLeftBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoRotation(-45, video) : croppers[cardCount]?.rotate(-45));
        rotateRightBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoRotation(45, video) : croppers[cardCount]?.rotate(45));
        flipHorizontalBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoFlip("X", video) : croppers[cardCount]?.scaleX(croppers[cardCount].getData().scaleX === 1 ? -1 : 1));
        flipVerticalBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoFlip("Y", video) : croppers[cardCount]?.scaleY(croppers[cardCount].getData().scaleY === 1 ? -1 : 1));
        zoomInBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoZoom(0.1, video) : croppers[cardCount]?.zoom(0.1));
        zoomOutBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoZoom(-0.1, video) : croppers[cardCount]?.zoom(-0.1));

        refreshMediaBtn.addEventListener("click", function () {
            const file = mediaInput.files[0] || thumbnailInput.files[0];
            if (!file || !file.type.startsWith("image")) return;
            resetMedia(cardCount);
            initializeCropper(file, cardCount);
        });

        applyCropBtn.addEventListener("click", function () {
            applyImageCrop(mediaInput, cardCount);
            applyImageCrop(thumbnailInput, cardCount);
        });
    }

    //function setupCardEventListeners(cardCount) {
    //    const mediaInput = document.getElementById(`MediaUploadInput${cardCount}`);
    //    const thumbnailInput = document.getElementById(`thumbnailimage${cardCount}`);
    //    const image = document.getElementById(`cropperImage${cardCount}`);
    //    const video = document.getElementById(`videoPlayer${cardCount}`);
    //    const modal = document.getElementById(`customModal${cardCount}`);
    //    const closeModal = document.getElementById(`closeModal${cardCount}`);
    //    const rotateLeftBtn = document.getElementById(`rotateLeft${cardCount}`);
    //    const rotateRightBtn = document.getElementById(`rotateRight${cardCount}`);
    //    const flipHorizontalBtn = document.getElementById(`flipHorizontal${cardCount}`);
    //    const flipVerticalBtn = document.getElementById(`flipVertical${cardCount}`);
    //    const zoomInBtn = document.getElementById(`zoomIn${cardCount}`);
    //    const zoomOutBtn = document.getElementById(`zoomOut${cardCount}`);
    //    const refreshMediaBtn = document.getElementById(`refreshMedia${cardCount}`);
    //    const applyCropBtn = document.getElementById(`applyCrop${cardCount}`);
    //    const mediaUploadBtn = document.getElementById(`mediaUploadBtn${cardCount}`);

    //    mediaInput.addEventListener("change", function (event) {
    //        handleMediaInputChange(event, cardCount);
    //    });

    //    thumbnailInput.addEventListener("change", function (event) {
    //        handleThumbnailInputChange(event, cardCount);
    //    });

    //    closeModal.addEventListener("click", function () {
    //        modal.style.display = "none";
    //        mediaInput.value = "";
    //        thumbnailInput.value = "";
    //        resetMedia(cardCount);
    //        mediaUploadBtn.style.display = "none"; // Hide upload button on close
    //    });

    //    rotateLeftBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoRotation(-45, video) : croppers[cardCount]?.rotate(-45));
    //    rotateRightBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoRotation(45, video) : croppers[cardCount]?.rotate(45));
    //    flipHorizontalBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoFlip("X", video) : croppers[cardCount]?.scaleX(croppers[cardCount].getData().scaleX === 1 ? -1 : 1));
    //    flipVerticalBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoFlip("Y", video) : croppers[cardCount]?.scaleY(croppers[cardCount].getData().scaleY === 1 ? -1 : 1));
    //    zoomInBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoZoom(0.1, video) : croppers[cardCount]?.zoom(0.1));
    //    zoomOutBtn.addEventListener("click", () => isVideo[cardCount] ? applyVideoZoom(-0.1, video) : croppers[cardCount]?.zoom(-0.1));

    //    refreshMediaBtn.addEventListener("click", function () {
    //        const file = mediaInput.files[0] || thumbnailInput.files[0];
    //        if (!file || !file.type.startsWith("image")) return;
    //        resetMedia(cardCount);
    //        initializeCropper(file, cardCount);
    //    });

    //    applyCropBtn.addEventListener("click", function () {
    //        applyImageCrop(mediaInput, cardCount);
    //        applyImageCrop(thumbnailInput, cardCount);
    //    });
    //}

    let videoData = {}; // Object to store video and thumbnail data
    function handleMediaInputChange(event, cardCount) {
        const file = event.target.files[0];
        if (!file) return;

        resetMedia(cardCount);
        initializeMedia(file, cardCount);
    }
    function handleThumbnailInputChange(event, cardCount) {
        const file = event.target.files[0];
        if (!file) return;

        resetMedia(cardCount);
        initializeCropper(file, cardCount);
    }
    function initializeMedia(file, cardCount) {
        const fileType = file.type.split("/")[0];
        const thumbnailContainer = document.getElementById(`thumbnailimage${cardCount}`)?.closest(".mb-3");
        const videoPlayer = document.getElementById(`videoPlayer${cardCount}`);
        const modal = document.getElementById(`customModal${cardCount}`);
        const mediaInput = document.getElementById(`MediaUploadInput${cardCount}`);
        const thumbnailInput = document.getElementById(`thumbnailimage${cardCount}`);

        console.log(`initializeMedia: File Type: ${fileType}, Card Count: ${cardCount}`);

        // Initially set the thumbnail input to null (empty)
        thumbnailInput.value = ''; // Reset the thumbnail input
        thumbnailInput.src = ''; // Clear the previous thumbnail display

        const dataTransfer = new DataTransfer();
        dataTransfer.items.add(file);
        mediaInput.files = dataTransfer.files; // ✅ Always set the file in mediaInput

        if (fileType === "image") {
            isVideo[cardCount] = false;
            thumbnailContainer.style.display = "none";
            initializeCropper(file, cardCount);
            modal.style.display = "block";

        } else if (fileType === "video") {
            isVideo[cardCount] = true;

            const videoUrl = URL.createObjectURL(file);
            const videoFile = file;

            // Display video player
            videoPlayer.src = videoUrl;
            videoPlayer.style.display = "block";
            modal.style.display = "none";

            // Remove existing entry for the same cardId from cardImages
            const filtered = cardImages.filter(ci => ci.cardId !== `card${cardCount}`);
            cardImages.splice(0, cardImages.length, ...filtered);

            // Store video info only (no thumbnail)
            cardImages.push({
                cardId: `card${cardCount}`,
                type: 'video',
                video: {
                    name: videoFile.name,
                    file: videoFile,
                    url: videoUrl
                }
                // Removed thumbnail block
            });

            console.log("Full cardImages list:", cardImages);

            // Assign video file to media input
            const mediaInput = document.getElementById(`MediaUploadInput${cardCount}`);
            const dataTransferVideo = new DataTransfer();
            dataTransferVideo.items.add(videoFile);
            mediaInput.files = dataTransferVideo.files;
        }

        //} else if (fileType === "video") {
        //    isVideo[cardCount] = true;
        //    console.log(`initializeMedia: isVideo[${cardCount}] set to true`);
        //    videoPlayer.src = URL.createObjectURL(file);
        //    videoPlayer.style.display = "block";
        //    modal.style.display = "none";

        //    thumbnailInput.src = ''; // Don't display the video thumbnail in the thumbnail input
        //    thumbnailContainer.style.display = "none"; // Hide the thumbnail container for videos

        //    generateVideoThumbnail(file, cardCount).then(thumbnailBlob => {
        //        videoData[cardCount] = {
        //            videoFile: file,
        //            thumbnailFile: thumbnailBlob
        //        };
        //    });
        //}
    }
    //function initializeCropper(file, cardCount) {
    //    const image = document.getElementById(`cropperImage${cardCount}`);
    //    const modal = document.getElementById(`customModal${cardCount}`);
    //    const reader = new FileReader();

    //    reader.onload = function (e) {
    //        image.src = e.target.result;
    //        image.style.display = "block";
    //        modal.style.display = "block";
    //        setupCropper(image, cardCount);
    //    };
    //    reader.readAsDataURL(file);
    //}



    //function initializeCropper(file, cardCount) {
    //    const image = document.getElementById(`cropperImage${cardCount}`);
    //    const modal = document.getElementById(`customModal${cardCount}`);
    //    const reader = new FileReader();

    //    reader.onload = function (e) {
    //        const img = new Image();
    //        img.onload = function () {
    //            const targetWidth = 1440;
    //            const targetHeight = 1080;

    //            // Create padded canvas always
    //            const canvas = document.createElement("canvas");
    //            canvas.width = targetWidth;
    //            canvas.height = targetHeight;
    //            const ctx = canvas.getContext("2d");

    //            // Use selected color from picker instead of hardcoded white
    //            const bgColor = window.bgColorForCard?.[cardCount] || "#FFFFFF";
    //            ctx.fillStyle = bgColor;
    //            ctx.fillRect(0, 0, targetWidth, targetHeight);

    //            // Scale image proportionally to fit inside target
    //            let scale = Math.min(targetWidth / img.width, targetHeight / img.height);
    //            let drawWidth = img.width * scale;
    //            let drawHeight = img.height * scale;

    //            // Center the image
    //            let offsetX = (targetWidth - drawWidth) / 2;
    //            let offsetY = (targetHeight - drawHeight) / 2;

    //            ctx.drawImage(img, offsetX, offsetY, drawWidth, drawHeight);

    //            // Set padded image as cropper source
    //            image.src = canvas.toDataURL("image/jpeg", 0.9);

    //            image.style.display = "block";
    //            modal.style.display = "block";
    //            setupCropper(image, cardCount);
    //        };
    //        img.src = e.target.result;
    //    };
    //    reader.readAsDataURL(file);
    //}

   function initializeCropper(file, cardCount) {
    const image = document.getElementById(`cropperImage${cardCount}`);
    const modal = document.getElementById(`customModal${cardCount}`);
    const reader = new FileReader();

    reader.onload = function (e) {
        const img = new Image();
        img.onload = function () {
            let aspectRatio = NaN, targetWidth, targetHeight;

            const templateType = document.getElementById("TemplateType")?.value;
            const mediaSize = document.getElementById("MediaSize")?.value;
            const cardOrientation = document.getElementById("CardOrientation")?.value;
            const cardAlignment = document.getElementById("CardAlignment")?.value;

            // 🔹 TemplateType = 2 ke liye mediaSize check
            if (templateType === "2") {
                if (mediaSize === "2") { // Short
                    aspectRatio = 5 / 4;
                    targetWidth = 960;
                    targetHeight = 720;
                    console.log("Card:", cardCount, "Aspect Ratio: 5:4, Resolution: 960x720");
                } else if (mediaSize === "1") { // Medium
                    aspectRatio = 4 / 3;
                    targetWidth = 1440;
                    targetHeight = 1080;
                    console.log("Card:", cardCount, "Aspect Ratio: 4:3, Resolution: 1440x1080");
                } else {
                    // Default fallback
                    targetWidth = 1440;
                    targetHeight = 1080;
                }
            } else {
                // Default agar templateType != 2
                targetWidth = 1440;
                targetHeight = 1080;
            }

            // 🔹 Padded canvas banate hain
            const canvas = document.createElement("canvas");
            canvas.width = targetWidth;
            canvas.height = targetHeight;
            const ctx = canvas.getContext("2d");

            // Background color from picker
            const bgColor = window.bgColorForCard?.[cardCount] || "#FFFFFF";
            ctx.fillStyle = bgColor;
            ctx.fillRect(0, 0, targetWidth, targetHeight);

            // Scale image proportionally
            let scale = Math.min(targetWidth / img.width, targetHeight / img.height);
            let drawWidth = img.width * scale;
            let drawHeight = img.height * scale;

            // Center image
            let offsetX = (targetWidth - drawWidth) / 2;
            let offsetY = (targetHeight - drawHeight) / 2;

            ctx.drawImage(img, offsetX, offsetY, drawWidth, drawHeight);

            // Final image load
            image.src = canvas.toDataURL("image/jpeg", 0.9);
            image.style.display = "block";
            modal.style.display = "block";

            // Pass aspect ratio into cropper
            setupCropper(image, cardCount, aspectRatio);
        };
        img.src = e.target.result;
    };
    reader.readAsDataURL(file);
}



    function setupCropper(imageElement, cardCount) {
        let aspectRatio = NaN;
        let outputWidth, outputHeight;

        const templateType = document.getElementById("TemplateType")?.value;
        const mediaSize = document.getElementById("MediaSize")?.value;
        const cardOrientation = document.getElementById("CardOrientation")?.value;
        const cardAlignment = document.getElementById("CardAlignment")?.value;

        if (templateType === "2") {
            if (mediaSize === "2") {
                aspectRatio = 5 / 4;
                outputWidth = 960;
                outputHeight = 720;
                console.log("Card:", cardCount, "Aspect Ratio: 5:4, Resolution: 960x720");
            } else if (mediaSize === "1") {
                aspectRatio = 4 / 3;
                outputWidth = 1440;
                outputHeight = 1080;
                console.log("Card:", cardCount, "Aspect Ratio: 4:3, Resolution: 1440x1080");
            }
        } else if (templateType === "1") {
            if (cardOrientation === "1") {
                if (mediaSize === "2") {
                    aspectRatio = 3 / 1;
                    outputWidth = 1440;
                    outputHeight = 480;
                    console.log("Card:", cardCount, "Aspect Ratio: 3:1, Resolution: 1440x480");
                } else if (mediaSize === "1") {
                    aspectRatio = 2 / 1;
                    outputWidth = 1440;
                    outputHeight = 720;
                    console.log("Card:", cardCount, "Aspect Ratio: 2:1, Resolution: 1440x720");
                }
            } else if (cardOrientation === "2" && cardAlignment === "1") {
                aspectRatio = 3 / 4;
                outputWidth = 768;
                outputHeight = 1024;
                console.log("Card:", cardCount, "Aspect Ratio: 3:4, Resolution: 768x1024");
            }
        } else {
            console.log("Card:", cardCount, "Aspect ratio reset to free mode");
        }

        croppers[cardCount] = new Cropper(imageElement, {
            aspectRatio: aspectRatio,
            viewMode: 2,
            movable: true,
            zoomable: true,
            rotatable: true,
            scalable: true,
            cropBoxMovable: true,
            cropBoxResizable: true,
            ready() {
                if (outputWidth && outputHeight) {
                    croppers[cardCount]?.setCropBoxData({ width: outputWidth, height: outputHeight });
                }
            }
        });
    }
    function applyImageCrop(inputElement, cardCount) {
        const file = inputElement.files[0];
        console.log(`applyImageCrop: Card ${cardCount}, Input ID: ${inputElement.id}`);

        // Check if file is video or image
        const currentVideoData = videoData[cardCount];
        const isVideoType = currentVideoData && currentVideoData.videoFile instanceof File;

        if (isVideoType && inputElement.id === `MediaUploadInput${cardCount}`) {
            // Handle video upload

            const videoFile = currentVideoData.videoFile;
            const videoUrl = URL.createObjectURL(videoFile);

            // Only update the thumbnail if a new one is uploaded.
            let thumbnailFile = null;
            if (inputElement.id === `MediaUploadInput${cardCount}`) {
                // Check if a new thumbnail is uploaded (from the thumbnail input)
                const thumbnailInput = document.getElementById(`thumbnailimage${cardCount}`);
                if (thumbnailInput && thumbnailInput.files[0]) {
                    const thumbnailFileFromInput = thumbnailInput.files[0];
                    thumbnailFile = thumbnailFileFromInput;
                } else {
                    // If no new thumbnail is selected, retain the old thumbnail
                    thumbnailFile = currentVideoData.thumbnailFile;
                }
            }

            // Convert Blob to File for the thumbnail if needed
            if (thumbnailFile && !(thumbnailFile instanceof File)) {
                const thumbnailBlob = currentVideoData.thumbnailFile;
                thumbnailFile = new File([thumbnailBlob], 'thumbnail.png', { type: 'image/png' });
            }

            // Generate thumbnail URL
            const thumbnailUrl = thumbnailFile ? URL.createObjectURL(thumbnailFile) : null;

            // Remove existing entry for the same cardId from cardImages
            const filtered = cardImages.filter(ci => ci.cardId !== `card${cardCount}`);
            cardImages.splice(0, cardImages.length, ...filtered);

            // Store video and thumbnail into cardImages
            cardImages.push({
                cardId: `card${cardCount}`,
                type: 'video',
                video: {
                    name: videoFile.name,
                    file: videoFile,
                    url: videoUrl
                },
                thumbnail: {
                    name: thumbnailFile ? thumbnailFile.name : '',
                    file: thumbnailFile,
                    url: thumbnailUrl
                }
            });
            console.log("Full cardImages list:", cardImages);

            // Assign video and thumbnail files to inputs
            const mediaInput = document.getElementById(`MediaUploadInput${cardCount}`);
            const dataTransferVideo = new DataTransfer();
            dataTransferVideo.items.add(videoFile);
            mediaInput.files = dataTransferVideo.files;

            // Update preview for video and thumbnail
            const previewCard = document.querySelector(`.card-preview[data-card-id="card${cardCount}"]`);
            if (previewCard) {
                const imageContainer = previewCard.querySelector('.image-container');
                if (imageContainer) {
                    imageContainer.innerHTML = `
                    <video controls style="display: block; width: 100%; height: 100%; object-fit: cover;">
                        <source src="${videoUrl}" type="${videoFile.type}">
                        Your browser does not support the video tag.
                    </video>
                `;
                }
            }

            if (thumbnailUrl) {
                const thumbnailPreview = document.querySelector(`.card-preview[data-card-id="card${cardCount}"] .thumbnail-container`);
                if (thumbnailPreview) {
                    thumbnailPreview.innerHTML = `<img src="${thumbnailUrl}" style="display: block; width: 100%; height: 100%; object-fit: cover;">`;
                }
            }
            const modal = document.getElementById(`customModal${cardCount}`);
            if (modal) modal.style.display = "none";

            document.getElementById("saveBtn")?.removeAttribute("disabled");
            updateRichCardPreview();
            validateMediacardsFile(cardCount);

        } else if (inputElement.id === `thumbnailimage${cardCount}`) {
            // Handle thumbnail upload logic separately
            //const thumbnailUrl = URL.createObjectURL(file);
            const previewCard = document.querySelector(`.card-preview[data-card-id="card${cardCount}"]`);
            if (previewCard) {
                const imageContainer = previewCard.querySelector('.image-container');
                //if (imageContainer) {
                //    imageContainer.innerHTML = `<img src="${thumbnailUrl}" style="display: block; width: 100%; height: 100%; object-fit: cover;">`;
                //}
            }

            updateRichCardPreview();
            validateMediacardsFile(cardCount);
        }
        else {
            // Image cropping logic (for non-video files)
            if (!file || !croppers[cardCount]) return;

            const fileName = file.name;
            const fileExtension = fileName.split('.').pop().toLowerCase();
            const allowedExtensions = ["png", "jpg", "jpeg", "gif"];
            if (!allowedExtensions.includes(fileExtension)) return;

            const croppedCanvas = croppers[cardCount].getCroppedCanvas();
            if (croppedCanvas) {
                const mimeTypeMap = {
                    png: "image/png",
                    jpg: "image/jpeg",
                    jpeg: "image/jpeg",
                    gif: "image/gif"
                };
                const mimeType = mimeTypeMap[fileExtension] || "image/jpeg";

                croppedCanvas.toBlob(async (blob) => {
                    if (!blob) {
                        console.error("Failed to create cropped blob for card:", cardCount);
                        return;
                    }

                    const croppedFile = new File([blob], fileName, { type: mimeType });
                    const imageUrl = URL.createObjectURL(blob);

                    // Filter out the old entry and replace contents of the same array
                    const filtered = cardImages.filter(ci => ci.cardId !== `card${cardCount}`);
                    cardImages.splice(0, cardImages.length, ...filtered);

                    // Push the new image data
                    cardImages.push({
                        cardId: `card${cardCount}`,
                        type: 'image',
                        name: fileName,
                        url: imageUrl,
                        file: croppedFile
                    });

                    console.log("Full cardImages:", cardImages);

                    const dataTransfer = new DataTransfer();
                    dataTransfer.items.add(croppedFile);
                    const mediaInput = document.getElementById(`MediaUploadInput${cardCount}`);
                    const imagePreview = document.getElementById(`imagePreview${cardCount}`);
                    mediaInput.croppedFile = dataTransfer.files;

                    if (imagePreview) {
                        imagePreview.src = imageUrl;
                    }

                    const modal = document.getElementById(`customModal${cardCount}`);
                    if (modal) modal.style.display = "none";

                    document.getElementById("saveBtn")?.removeAttribute("disabled");

                    const previewCard = document.querySelector(`.card-preview[data-card-id="card${cardCount}"]`);
                    if (previewCard) {
                        const imageContainer = previewCard.querySelector('.image-container');
                        if (imageContainer) {
                            imageContainer.innerHTML = `<img src="${imageUrl}" style="display: block; width: 100%; height: 100%; object-fit: cover;">`;
                        }
                    }

                    updateRichCardPreview();
                    validateMediacardsFile(cardCount);
                }, mimeType);
            }
        }
    }

    async function validateMediacardsFile(cardCount) {
        let fileInput = document.getElementById(`MediaUploadInput${cardCount}`);
        let thumbnailInput = document.getElementById(`thumbnailimage${cardCount}`);
        let fileError = document.getElementById(`fileError${cardCount}`);
        let thumbError = document.getElementById(`thumbError${cardCount}`);

        let file = fileInput?.croppedFile[0];
        let thumbFile = thumbnailInput?.files[0];

        if (!file) {
            if (fileError) {
                fileError.textContent = "Please select a media file first!";
                fileError.style.display = "block";
            }
            return false;
        }

        let fileType = file.type.split("/")[0]; // "image" or "video"

        if (fileType !== "image" && fileType !== "video") {
            if (fileError) {
                fileError.textContent = "Invalid media file type.";
                fileError.style.display = "block";
            }
            return false;
        }

        //if (fileType === "image") {
        //    if (file.size > 2 * 1024 * 1024)
        //        if (fileError) {
        //            fileError.textContent = "Image size must be less than 2MB.";
        //            fileError.style.display = "block";
        //            setTimeout(() => { fileError.style.display = "none"; }, 5000);
        //            fileInput.value = ""; // clear input
        //        }
        //    return false;
        //}

        if (fileType === "image") {
            if (file.size > 2 * 1024 * 1024) {
                if (fileError) {
                    fileError.textContent = "Image size must be less than 2MB.";
                    fileError.style.display = "block";
                    setTimeout(() => { fileError.style.display = "none"; }, 8000);
                }
                // Clear both the input and croppedFile
                if (fileInput) {
                    fileInput.value = "";
                    delete fileInput.croppedFile; // This is the key change
                }
                return false;
            }
        }
        if (fileType === "video") {
            if (!thumbFile) {
                if (thumbError) {
                    thumbError.textContent = "Please upload a thumbnail image for the video!";
                    thumbError.style.display = "block";
                }
                return false;
            }

            if (thumbFile.type.split("/")[0] !== "image") {
                if (thumbError) {
                    thumbError.textContent = "Thumbnail must be an image.";
                    thumbError.style.display = "block";
                }
                return false;
            }

            if (file.size >= 10 * 1024 * 1024) {
                if (fileError) {
                    fileError.textContent = "Video size must be 10MB or less.";
                    fileError.style.display = "block";
                    setTimeout(() => { fileError.style.display = "none"; }, 5000);
                }
                return false;
            }

            if (thumbFile.size >= 2 * 1024 * 1024) {
                if (thumbError) {
                    thumbError.textContent = "Thumbnail size must be less than 2MB.";
                    thumbError.style.display = "block";
                    setTimeout(() => { thumbError.style.display = "none"; }, 5000);
                }
                return false;
            }
        }

        document.getElementById("saveBtn").disabled = false;
        if (fileError) fileError.style.display = "none";
        if (thumbError) thumbError.style.display = "none";

        return true;
    }
    function applyVideoRotation(deg, videoElement) {
        videoElement.dataset.rotate = parseInt(videoElement.dataset.rotate || 0) + deg;
        applyVideoTransform(videoElement);
    }
    function applyVideoFlip(axis, videoElement) {
        videoElement.dataset[axis === "X" ? "scaleX" : "scaleY"] = parseInt(videoElement.dataset[axis === "X" ? "scaleX" : "scaleY"]) === 1 ? -1 : 1;
        applyVideoTransform(videoElement);
    }
    function applyVideoZoom(amount, videoElement) {
        videoElement.dataset.scale = Math.max(0.5, parseFloat(videoElement.dataset.scale || 1) + amount);
        applyVideoTransform(videoElement);
    }
    function applyVideoTransform(videoElement) {
        const rotate = videoElement.dataset.rotate || 0;
        const scaleX = videoElement.dataset.scaleX || 1;
        const scaleY = videoElement.dataset.scaleY || 1;
        const scale = videoElement.dataset.scale || 1;
        videoElement.style.transform = `rotate(<span class="math-inline">\{rotate\}deg\) scaleX\(</span>{scaleX}) scaleY(<span class="math-inline">\{scaleY\}\) scale\(</span>{scale})`;
    }

    let titleTextarea = document.getElementById(`textcard${cardCount}`);
    let titleCharCount = document.getElementById(`charCount${cardCount}`);
    let descTextarea = document.getElementById(`CardDescription${cardCount}`);
    let descCharCount = document.getElementById(`descCharCount${cardCount}`);

    let maxTitleLength = 40;
    let maxDescLength = 118;

    titleTextarea.addEventListener("input", function () {
        titleCharCount.textContent = `${this.value.length}/${maxTitleLength}`;
    });

    descTextarea.addEventListener("input", function () {
        descCharCount.textContent = `${this.value.length}/${maxDescLength}`;
    });

    let emojiTitlePickerContainer = document.getElementById(`emojiPickerTitle${cardCount}`);
    let emojiDescPickerContainer = document.getElementById(`emojiPickerDesc${cardCount}`);

    let emojiTitlePicker = new EmojiMart.Picker({
        onEmojiSelect: (emoji) => {
            let cursorPos = titleTextarea.selectionStart;
            let textBefore = titleTextarea.value.substring(0, cursorPos);
            let textAfter = titleTextarea.value.substring(cursorPos);
            titleTextarea.value = textBefore + emoji.native + textAfter;
            titleTextarea.focus();
            titleTextarea.selectionStart = titleTextarea.selectionEnd = cursorPos + emoji.native.length;
            titleCharCount.textContent = `${titleTextarea.value.length}/${maxTitleLength}`;
        },
        skin: 3,
        theme: "light"
    });

    let emojiDescPicker = new EmojiMart.Picker({
        onEmojiSelect: (emoji) => {
            let cursorPos = descTextarea.selectionStart;
            let textBefore = descTextarea.value.substring(0, cursorPos);
            let textAfter = descTextarea.value.substring(cursorPos);
            descTextarea.value = textBefore + emoji.native + textAfter;
            descTextarea.focus();
            descTextarea.selectionStart = descTextarea.selectionEnd = cursorPos + emoji.native.length;
            descCharCount.textContent = `${descTextarea.value.length}/${maxDescLength}`;
        },
        skin: 3,
        theme: "light"
    });

    emojiTitlePickerContainer.appendChild(emojiTitlePicker);
    emojiDescPickerContainer.appendChild(emojiDescPicker);

    document.getElementById(`emojiBtnTitle${cardCount}`).addEventListener("click", function (event) {
        event.stopPropagation();
        document.querySelectorAll(".emojiPickerContainer").forEach(el => el.style.display = "none");
        emojiTitlePickerContainer.style.display = emojiTitlePickerContainer.style.display === "none" ? "block" : "none";
    });

    document.getElementById(`emojiBtnDesc${cardCount}`).addEventListener("click", function (event) {
        event.stopPropagation();
        document.querySelectorAll(".emojiPickerContainer").forEach(el => el.style.display = "none");
        emojiDescPickerContainer.style.display = emojiDescPickerContainer.style.display === "none" ? "block" : "none";
    });

    document.addEventListener("click", function (event) {
        if (!event.target.classList.contains("emojiBtn") && !event.target.closest(".emojiPickerContainer")) {
            document.querySelectorAll(".emojiPickerContainer").forEach(el => el.style.display = "none");
        }
    });
}


//function showCard(cardId) {
//    if (activeCard) {
//        document.getElementById(activeCard).style.display = 'none';
//    }
//    document.getElementById(cardId).style.display = 'block';
//    activeCard = cardId;

//    if (!cardHistory.includes(cardId)) {
//        cardHistory.push(cardId);
//    }

//    updateHeader(); // Ensure the active card gets updated in the header
//}
//function updateHeader() {
//    let header = document.getElementById('header');
//    header.innerHTML = '';

//    cardHistory.forEach(cardId => {
//        if (!cardId.startsWith("card")) return; // Ensure valid card ID format

//        let cardNum = cardId.replace('card', '').trim(); // Extract number correctly

//        if (isNaN(cardNum) || cardNum === "") return; // Prevent NaN issues

//        let cardTab = document.createElement('div'); // Wrapper for tab and close button
//        cardTab.className = 'card-tab';
//        cardTab.onclick = function () { showCard(cardId); };

//        let cardText = document.createElement('span');
//        cardText.innerText = `Card ${cardNum}`;

//        let closeBtn = document.createElement('button');
//        closeBtn.innerText = 'X';
//        closeBtn.onclick = function (event) {
//            event.stopPropagation(); // Prevent triggering card selection when closing
//            closeCard(cardId);
//        };
//        closeBtn.className = 'close-btn';

//        cardTab.appendChild(cardText);
//        cardTab.appendChild(closeBtn);

//        // Apply active class if it's the selected card
//        if (cardId === activeCard) {
//            cardTab.classList.add('active-card');
//        }

//        header.appendChild(cardTab);
//    });

//    header.style.display = cardHistory.length ? 'block' : 'none';
//}
function closeCard(cardId) {
    // Get the numeric ID from the cardId string (e.g., extract 3 from "card3")
    const closedCardNum = parseInt(cardId.replace('card', ''));

    // Remove the card element
    const cardElement = document.getElementById(cardId);
    if (cardElement) {
        cardElement.remove();
    }

    // Remove from card history
    cardHistory = cardHistory.filter(id => id !== cardId);

    // Update the active card if needed
    if (activeCard === cardId) {
        activeCard = cardHistory.length > 0 ? cardHistory[cardHistory.length - 1] : null;
        if (activeCard) {
            const activeCardElement = document.getElementById(activeCard);
            if (activeCardElement) {
                activeCardElement.style.display = 'block';
            }
        }
    }

    // Renumber all cards that have a higher number than the closed card
    renumberCards(closedCardNum);

    // Update header
    updateHeader();

    // Decrement the card count
    cardCount--;

    // Update rich card preview
    updateRichCardPreview();
}
function renumberCards(closedCardNum) {
    // Find all cards with a higher number than the closed card
    for (let i = closedCardNum + 1; i <= cardCount; i++) {
        const oldCardId = `card${i}`;
        const newCardId = `card${i - 1}`;

        // Get the card element
        const cardElement = document.getElementById(oldCardId);
        if (!cardElement) continue; // Skip if element doesn't exist

        // Update card ID
        cardElement.id = newCardId;

        // Update inner elements
        updateCardElementIds(cardElement, i, i - 1);

        // Update card history array
        const historyIndex = cardHistory.indexOf(oldCardId);
        if (historyIndex !== -1) {
            cardHistory[historyIndex] = newCardId;
        }

        // Update active card reference if needed
        if (activeCard === oldCardId) {
            activeCard = newCardId;
        }
    }
}
function updateCardElementIds(cardElement, oldNum, newNum) {
    // Update all relevant IDs and attributes inside the card

    // Character count spans
    const charCountSpan = cardElement.querySelector(`#charCount${oldNum}`);
    if (charCountSpan) charCountSpan.id = `charCount${newNum}`;

    const descCharCountSpan = cardElement.querySelector(`#descCharCount${oldNum}`);
    if (descCharCountSpan) descCharCountSpan.id = `descCharCount${newNum}`;

    // Textareas
    const titleTextarea = cardElement.querySelector(`#textcard${oldNum}`);
    if (titleTextarea) {
        titleTextarea.id = `textcard${newNum}`;
        titleTextarea.placeholder = `Card ${newNum}`;
    }

    const descTextarea = cardElement.querySelector(`#CardDescription${oldNum}`);
    if (descTextarea) {
        descTextarea.id = `CardDescription${newNum}`;
        descTextarea.placeholder = `Description for Card ${newNum}`;
    }

    // Buttons
    const addVarBtn = cardElement.querySelector(`#addVariable${oldNum}`);
    if (addVarBtn) addVarBtn.id = `addVariable${newNum}`;

    const addVarDescBtn = cardElement.querySelector(`#addVar${oldNum}`);
    if (addVarDescBtn) addVarDescBtn.id = `addVar${newNum}`;

    // Emoji pickers
    const emojiPickerTitle = cardElement.querySelector(`#emojiPickerTitle${oldNum}`);
    if (emojiPickerTitle) emojiPickerTitle.id = `emojiPickerTitle${newNum}`;

    const emojiPickerDesc = cardElement.querySelector(`#emojiPickerDesc${oldNum}`);
    if (emojiPickerDesc) emojiPickerDesc.id = `emojiPickerDesc${newNum}`;

    // Emoji buttons
    const emojiBtns = cardElement.querySelectorAll('.emojiBtn');
    emojiBtns.forEach(btn => {
        if (btn.dataset.target === `textcard${oldNum}`) {
            btn.dataset.target = `textcard${newNum}`;
        } else if (btn.dataset.target === `CardDescription${oldNum}`) {
            btn.dataset.target = `CardDescription${newNum}`;
        }
    });
}


//simple crop image or video
let cropper;
let video = document.getElementById("videoPlayer");
let mediaInput = document.getElementById("MediaUploadInput");
let thumbnailInput = document.getElementById("thumbnailimage");
let image = document.getElementById("cropperImage");
let isVideo = false;
function resetMedia() {
    // Check if cropper exists and destroy it
    if (cropper) {
        cropper.destroy();
        cropper = null;
    }

    // Reset image settings
    image.src = "";
    image.style.display = "none";

    // Reset video settings
    video.src = "";
    video.autoplay = false;  // Ensure autoplay is disabled
    video.pause();  // Explicitly pause the video if it's playing
    video.currentTime = 0;  // Reset video playback to the start
    video.style.display = "none";
    video.style.transform = "none";
    video.dataset.rotate = "0";
    video.dataset.scaleX = "1";
    video.dataset.scaleY = "1";
    video.dataset.scale = "1";
}

document.getElementById("CardOrientation").addEventListener("change", function () {
    if (this.value === "2") {
        document.getElementById("CardAlignment").value = "1";
    }
});

// Validate file upload for horizontal orientation
document.getElementById("MediaUploadInput").addEventListener("change", function () {
    const orientation = document.getElementById("CardOrientation").value;
    const file = this.files[0];
    const fileError = document.getElementById("fileError");

    if (!file) return;

    const isVideo = file.type.startsWith("video/");
    const isImage = file.type.startsWith("image/");

    // If horizontal and file is a video
    if (orientation === "2" && isVideo) {
        fileError.style.display = "block";
        fileError.innerText = "Video is not supported. Please upload an image.";
        this.value = ""; // Clear the file input
        return;
    }

    // If valid image or allowed
    fileError.style.display = "none";
    fileError.innerText = "";
});

//mediaInput.addEventListener("change", function (event) {
//    let file = event.target.files[0];
//    if (!file) return;

//    resetMedia();

//    let fileType = file.type.split("/")[0]; // Get file type (image or video)
//    let aspectRatio = NaN, outputWidth, outputHeight;
//    let thumbnail = document.getElementById("thumbnailimage").closest(".mb-3");

//    let templateType = document.getElementById("TemplateType")?.value;
//    let cardOrientation = document.getElementById("CardOrientation")?.value;
//    let mediaSize = document.getElementById("MediaSize")?.value;
//    let cardAlignment = document.getElementById("CardAlignment")?.value;

//    if (templateType === "1") {
//        if (cardOrientation === "1") {
//            if (mediaSize === "2") {
//                aspectRatio = 3 / 1;
//                outputWidth = 1440;
//                outputHeight = 480;
//            } else if (mediaSize === "1") {
//                aspectRatio = 2 / 1;
//                outputWidth = 1440;
//                outputHeight = 720;
//            } else if (mediaSize === "3") { // ✅ NEW CASE: Tall (1:1)
//                aspectRatio = 1 / 1;
//                outputWidth = 1440;
//                outputHeight = 1440;
//            } outputHeight = 1024;
//        } else if (cardOrientation === "2" && (cardAlignment === "1" || cardAlignment === "2")) {
//            aspectRatio = 3 / 4;
//            outputWidth = 768;
//            outputHeight = 1024;
//        }

//    }

//    if (fileType === "image") {
//        isVideo = false;
//        thumbnail.style.display = "none"; // Hide thumbnail if an image is selected

//        let reader = new FileReader();
//        reader.onload = function (e) {
//            image.src = e.target.result;
//            image.style.display = "block";
//            document.getElementById("customModal").style.display = "block";

//            cropper = new Cropper(image, {
//                aspectRatio: aspectRatio,
//                viewMode: 2,
//                movable: true,
//                zoomable: true,
//                rotatable: true,
//                scalable: true,
//                cropBoxMovable: true,
//                cropBoxResizable: true,
//                ready() {
//                    if (outputWidth && outputHeight) {
//                        cropper.setCropBoxData({ width: outputWidth, height: outputHeight });
//                    }
//                }
//            });
//        };
//        reader.readAsDataURL(file);
//    }
//    else if (fileType === "video") {
//        isVideo = true;
//        video.src = URL.createObjectURL(file);
//        video.style.display = "block";
//        document.getElementById("customModal").style.display = "none";

//        // Generate thumbnail
//        let videoElement = document.createElement("video");
//        let canvas = document.createElement("canvas");
//        let ctx = canvas.getContext("2d");

//        videoElement.src = URL.createObjectURL(file);
//        videoElement.currentTime = 2;

//        videoElement.addEventListener("seeked", function () {
//            canvas.width = 100;
//            canvas.height = 100;
//            ctx.drawImage(videoElement, 0, 0, canvas.width, canvas.height);

//            thumbnail.src = canvas.toDataURL("image/png");
//            thumbnail.style.display = "none";
//            videoElement.remove();
//        });

//        videoElement.load();

//        // ✅ Set original video to mediaUploadBtn for upload
//        let dataTransfer = new DataTransfer();
//        dataTransfer.items.add(file);
//        document.getElementById("mediaUploadBtn").files = dataTransfer.files;
//        document.getElementById("mediaUploadBtn").style.display = "block";

//    }
//});

mediaInput.addEventListener("change", function (event) {
    let file = event.target.files[0];
    if (!file) return;

    resetMedia();

    let fileType = file.type.split("/")[0]; // image or video
    let aspectRatio = NaN, outputWidth, outputHeight;
    let thumbnail = document.getElementById("thumbnailimage").closest(".mb-3");

    let templateType = document.getElementById("TemplateType")?.value;
    let cardOrientation = document.getElementById("CardOrientation")?.value;
    let mediaSize = document.getElementById("MediaSize")?.value;
    let cardAlignment = document.getElementById("CardAlignment")?.value;

    // ✅ Determine crop size based on template & settings
    if (templateType === "1") {
        if (cardOrientation === "1") {
            if (mediaSize === "2") {
                aspectRatio = 3 / 1;
                outputWidth = 1440;
                outputHeight = 480;
            } else if (mediaSize === "1") {
                aspectRatio = 2 / 1;
                outputWidth = 1440;
                outputHeight = 720;
            } else if (mediaSize === "3") { // 1:1 square
                aspectRatio = 1 / 1;
                outputWidth = 1440;
                outputHeight = 1440;
            }
        } else if (cardOrientation === "2" && (cardAlignment === "1" || cardAlignment === "2")) {
            aspectRatio = 3 / 4;
            outputWidth = 768;
            outputHeight = 1024;
        }
    }

    // Handle images
    if (fileType === "image") {
        isVideo = false;
        thumbnail.style.display = "none";

        let reader = new FileReader();
        reader.onload = function (e) {
            const img = new Image();
            img.onload = function () {
                let finalImageSrc;

                if (outputWidth && outputHeight) {
                    // Create padded canvas
                    let canvas = document.createElement("canvas");
                    canvas.width = outputWidth;
                    canvas.height = outputHeight;
                    let ctx = canvas.getContext("2d");

                    // Get selected background color from color picker, fallback to white
                    let selectedBgColor = document.getElementById("bgColorPicker")?.value || "#FFFFFF";

                    // Fill with selected background color
                    ctx.fillStyle = selectedBgColor;
                    ctx.fillRect(0, 0, canvas.width, canvas.height);

                    // Scale proportionally
                    let scale = Math.min(outputWidth / img.width, outputHeight / img.height);
                    let newWidth = img.width * scale;
                    let newHeight = img.height * scale;

                    // Center inside canvas
                    let x = (outputWidth - newWidth) / 2;
                    let y = (outputHeight - newHeight) / 2;

                    ctx.drawImage(img, x, y, newWidth, newHeight);

                    finalImageSrc = canvas.toDataURL("image/png");
                } else {
                    // If no crop size defined, use original image
                    finalImageSrc = e.target.result;
                }

                // Set image in modal
                image.src = finalImageSrc;
                image.style.display = "block";
                document.getElementById("customModal").style.display = "block";

                // Initialize cropper
                cropper = new Cropper(image, {
                    aspectRatio: aspectRatio,
                    viewMode: 2,
                    movable: true,
                    zoomable: true,
                    rotatable: true,
                    scalable: true,
                    cropBoxMovable: true,
                    cropBoxResizable: true,
                    ready() {
                        if (outputWidth && outputHeight) {
                            cropper.setCropBoxData({
                                width: outputWidth,
                                height: outputHeight
                            });
                        }
                    }
                });
            };
            img.src = e.target.result;
        };
        reader.readAsDataURL(file);
    }

    // Handle videos
    else if (fileType === "video") {
        isVideo = true;
        video.src = URL.createObjectURL(file);
        video.style.display = "block";
        document.getElementById("customModal").style.display = "none";

        // Generate thumbnail
        let videoElement = document.createElement("video");
        let canvas = document.createElement("canvas");
        let ctx = canvas.getContext("2d");

        videoElement.src = URL.createObjectURL(file);
        videoElement.currentTime = 2;

        videoElement.addEventListener("seeked", function () {
            canvas.width = 100;
            canvas.height = 100;
            ctx.drawImage(videoElement, 0, 0, canvas.width, canvas.height);

            thumbnail.src = canvas.toDataURL("image/png");
            thumbnail.style.display = "none";
            videoElement.remove();
        });

        videoElement.load();

        // Set original video to upload input
        let dataTransfer = new DataTransfer();
        dataTransfer.items.add(file);
        document.getElementById("mediaUploadBtn").files = dataTransfer.files;
        document.getElementById("mediaUploadBtn").style.display = "block";
    }
});


let colorChangeTimeout;

document.getElementById("bgColorPicker").addEventListener("input", function () {
    // Store selected color globally
    window.bgColorForCard = this.value;

    // Clear previous timer so we only run after user stops dragging
    clearTimeout(colorChangeTimeout);

    // Wait 300ms after last movement before reprocessing
    colorChangeTimeout = setTimeout(() => {
        const file = mediaInput.files[0];
        if (file && file.type.startsWith("image")) {
            const event = new Event('change');
            mediaInput.dispatchEvent(event);
        }
    }, 300);
});



//mediaInput.addEventListener("change", function (event) {
//    let file = event.target.files[0];
//    if (!file) return;

//    resetMedia();

//    let fileType = file.type.split("/")[0]; // image or video
//    let aspectRatio = NaN, outputWidth, outputHeight;
//    let thumbnail = document.getElementById("thumbnailimage").closest(".mb-3");

//    let templateType = document.getElementById("TemplateType")?.value;
//    let cardOrientation = document.getElementById("CardOrientation")?.value;
//    let mediaSize = document.getElementById("MediaSize")?.value;
//    let cardAlignment = document.getElementById("CardAlignment")?.value;

//    // ✅ Determine crop size based on template & settings
//    if (templateType === "1") {
//        if (cardOrientation === "1") {
//            if (mediaSize === "2") {
//                aspectRatio = 3 / 1;
//                outputWidth = 1440;
//                outputHeight = 480;
//            } else if (mediaSize === "1") {
//                aspectRatio = 2 / 1;
//                outputWidth = 1440;
//                outputHeight = 720;
//            } else if (mediaSize === "3") { // 1:1 square
//                aspectRatio = 1 / 1;
//                outputWidth = 1440;
//                outputHeight = 1440;
//            }
//        } else if (cardOrientation === "2" && (cardAlignment === "1" || cardAlignment === "2")) {
//            aspectRatio = 3 / 4;
//            outputWidth = 768;
//            outputHeight = 1024;
//        }
//    }

//    // Handle images
//    if (fileType === "image") {
//        isVideo = false;
//        thumbnail.style.display = "none";

//        let reader = new FileReader();
//        reader.onload = function (e) {
//            const img = new Image();
//            img.onload = function () {
//                let finalImageSrc;

//                if (outputWidth && outputHeight) {
//                    // Create padded canvas
//                    let canvas = document.createElement("canvas");
//                    canvas.width = outputWidth;
//                    canvas.height = outputHeight;
//                    let ctx = canvas.getContext("2d");

//                    // Fill with background color (white)
//                    ctx.fillStyle = "#FFFFFF";
//                    ctx.fillRect(0, 0, canvas.width, canvas.height);

//                    // Scale proportionally
//                    let scale = Math.min(outputWidth / img.width, outputHeight / img.height);
//                    let newWidth = img.width * scale;
//                    let newHeight = img.height * scale;

//                    // Center inside canvas
//                    let x = (outputWidth - newWidth) / 2;
//                    let y = (outputHeight - newHeight) / 2;

//                    ctx.drawImage(img, x, y, newWidth, newHeight);

//                    finalImageSrc = canvas.toDataURL("image/png");
//                } else {
//                    // If no crop size defined, use original image
//                    finalImageSrc = e.target.result;
//                }

//                // Set image in modal
//                image.src = finalImageSrc;
//                image.style.display = "block";
//                document.getElementById("customModal").style.display = "block";

//                // Initialize cropper
//                cropper = new Cropper(image, {
//                    aspectRatio: aspectRatio,
//                    viewMode: 2,
//                    movable: true,
//                    zoomable: true,
//                    rotatable: true,
//                    scalable: true,
//                    cropBoxMovable: true,
//                    cropBoxResizable: true,
//                    ready() {
//                        if (outputWidth && outputHeight) {
//                            cropper.setCropBoxData({
//                                width: outputWidth,
//                                height: outputHeight
//                            });
//                        }
//                    }
//                });
//            };
//            img.src = e.target.result;
//        };
//        reader.readAsDataURL(file);
//    }

//    // Handle videos
//    else if (fileType === "video") {
//        isVideo = true;
//        video.src = URL.createObjectURL(file);
//        video.style.display = "block";
//        document.getElementById("customModal").style.display = "none";

//        // Generate thumbnail
//        let videoElement = document.createElement("video");
//        let canvas = document.createElement("canvas");
//        let ctx = canvas.getContext("2d");

//        videoElement.src = URL.createObjectURL(file);
//        videoElement.currentTime = 2;

//        videoElement.addEventListener("seeked", function () {
//            canvas.width = 100;
//            canvas.height = 100;
//            ctx.drawImage(videoElement, 0, 0, canvas.width, canvas.height);

//            thumbnail.src = canvas.toDataURL("image/png");
//            thumbnail.style.display = "none";
//            videoElement.remove();
//        });

//        videoElement.load();

//        // Set original video to upload input
//        let dataTransfer = new DataTransfer();
//        dataTransfer.items.add(file);
//        document.getElementById("mediaUploadBtn").files = dataTransfer.files;
//        document.getElementById("mediaUploadBtn").style.display = "block";
//    }
//});


thumbnailInput.addEventListener("change", function (event) {
    let thumbFile = event.target.files[0];
    if (!thumbFile) return;

    resetMedia();

    let fileType = thumbFile.type.split("/")[0]; // Get file type (image or video)
    let aspectRatio = NaN, outputWidth, outputHeight;
    let thumbnail = document.getElementById("thumbnailimage").closest(".mb-3");

    let templateType = document.getElementById("TemplateType")?.value;
    let cardOrientation = document.getElementById("CardOrientation")?.value;
    let mediaSize = document.getElementById("MediaSize")?.value;
    let cardAlignment = document.getElementById("CardAlignment")?.value;

    if (templateType === "1") {
        if (cardOrientation === "1") {
            if (mediaSize === "2") {
                aspectRatio = 3 / 1;
                outputWidth = 1440;
                outputHeight = 480;
            } else if (mediaSize === "1") {
                aspectRatio = 2 / 1;
                outputWidth = 1440;
                outputHeight = 720;
            }
        } else if (cardOrientation === "2" && cardAlignment === "1") {
            aspectRatio = 3 / 4;
            outputWidth = 768;
            outputHeight = 1024;
        }
    }
    isVideo = false;

    let reader = new FileReader();
    reader.onload = function (e) {
        image.src = e.target.result;
        image.style.display = "block";
        document.getElementById("customModal").style.display = "block";

        cropper = new Cropper(image, {
            aspectRatio: aspectRatio,
            viewMode: 2,
            movable: true,
            zoomable: true,
            rotatable: true,
            scalable: true,
            cropBoxMovable: true,
            cropBoxResizable: true,
            ready() {
                if (outputWidth && outputHeight) {
                    cropper.setCropBoxData({ width: outputWidth, height: outputHeight });
                }
            }
        });
    };
    reader.readAsDataURL(thumbFile);
});
function addEventListeners() {
    document.querySelector(".close").addEventListener("click", function () {
        document.getElementById("customModal").style.display = "none";
        mediaInput.value = "";
        thumbnailInput.value = "";
        resetMedia();

        document.getElementById("mediaUploadBtn").style.display = "none"; // Hide upload button on close
    });


    document.getElementById("rotateLeft").addEventListener("click", () => isVideo ? applyRotation(-45) : cropper?.rotate(-45));
    document.getElementById("rotateRight").addEventListener("click", () => isVideo ? applyRotation(45) : cropper?.rotate(45));
    document.getElementById("flipHorizontal").addEventListener("click", () => isVideo ? applyFlip("X") : cropper?.scaleX(cropper.getData().scaleX === 1 ? -1 : 1));
    document.getElementById("flipVertical").addEventListener("click", () => isVideo ? applyFlip("Y") : cropper?.scaleY(cropper.getData().scaleY === 1 ? -1 : 1));
    document.getElementById("zoomIn").addEventListener("click", () => isVideo ? applyZoom(0.1) : cropper?.zoom(0.1));
    document.getElementById("zoomOut").addEventListener("click", () => isVideo ? applyZoom(-0.1) : cropper?.zoom(-0.1));
    //document.getElementById("applyCrop").addEventListener("click", () => isVideo ? captureVideoFrame() : applyImageCrop());

    document.getElementById("refreshMedia").addEventListener("click", function () {
        let file = mediaInput.files[0];
        if (!file || !file.type.startsWith("image")) return; // Ensuring it's an image before processing
        resetMedia();

        let templateType = document.getElementById("TemplateType")?.value;
        let cardOrientation = document.getElementById("CardOrientation")?.value;
        let mediaSize = document.getElementById("MediaSize")?.value;
        let cardAlignment = document.getElementById("CardAlignment")?.value;

        let aspectRatio = NaN, outputWidth, outputHeight;

        if (templateType === "1") {
            if (cardOrientation === "1") {
                if (mediaSize === "2") {
                    aspectRatio = 3 / 1;
                    outputWidth = 1440;
                    outputHeight = 480;
                } else if (mediaSize === "1") {
                    aspectRatio = 2 / 1;
                    outputWidth = 1440;
                    outputHeight = 720;
                }
            } else if (cardOrientation === "2" && cardAlignment === "1") {
                aspectRatio = 3 / 4;
                outputWidth = 768;
                outputHeight = 1024;
            }
        }

        let reader = new FileReader();
        reader.onload = function (e) {
            image.src = e.target.result;
            image.style.display = "block";
            document.getElementById("customModal").style.display = "block";

            cropper = new Cropper(image, {
                aspectRatio: aspectRatio,
                viewMode: 2,
                movable: true,
                zoomable: true,
                rotatable: true,
                scalable: true,
                crop() {
                    if (outputWidth && outputHeight) {
                        cropper.setCropBoxData({ width: outputWidth, height: outputHeight });
                    }
                }
            });
        };
        reader.readAsDataURL(file);
    });

    document.getElementById(`refreshMedia`).addEventListener("click", function () {
        let thumbFile = thumbnailInput.files[0];
        if (!thumbFile) return;
        resetMedia();

        let templateType = document.getElementById("TemplateType")?.value;
        let cardOrientation = document.getElementById("CardOrientation")?.value;
        let mediaSize = document.getElementById("MediaSize")?.value;
        let cardAlignment = document.getElementById("CardAlignment")?.value;

        let aspectRatio = NaN, outputWidth, outputHeight;

        if (templateType === "1") {
            if (cardOrientation === "1") {
                if (mediaSize === "2") {
                    aspectRatio = 3 / 1;
                    outputWidth = 1440;
                    outputHeight = 480;
                } else if (mediaSize === "1") {
                    aspectRatio = 2 / 1;
                    outputWidth = 1440;
                    outputHeight = 720;
                }
            } else if (cardOrientation === "2" && cardAlignment === "1") {
                aspectRatio = 3 / 4;
                outputWidth = 768;
                outputHeight = 1024;
            }
        }

        let reader = new FileReader();
        reader.onload = function (e) {
            image.src = e.target.result;
            image.style.display = "block";
            document.getElementById(`customModal`).style.display = "block";

            cropper = new Cropper(image, {
                aspectRatio: aspectRatio,
                viewMode: 2,
                movable: true,
                zoomable: true,
                rotatable: true,
                scalable: true,
                crop() {
                    if (outputWidth && outputHeight) {
                        cropper.setCropBoxData({ width: outputWidth, height: outputHeight });
                    }
                }
            });
        };
        reader.readAsDataURL(thumbFile);
    });
}
addEventListeners();

document.getElementById("applyCrop").addEventListener("click", function () {
    applyImageCrop(mediaInput);
    applyImageCrop(thumbnailInput);
});
function applyImageCrop(inputElement) {
    let file = inputElement.files[0];
    if (!file) return;

    let fileName = file.name;
    let fileExtension = file.name.split('.').pop().toLowerCase();

    let allowedExtensions = ["png", "jpg", "jpeg", "gif"];
    if (!allowedExtensions.includes(fileExtension)) return;

    let croppedCanvas = cropper.getCroppedCanvas();
    if (croppedCanvas) {
        let mimeTypeMap = {
            png: "image/png",
            jpg: "image/jpeg",
            jpeg: "image/jpeg",
            gif: "image/gif"
        };
        let mimeType = mimeTypeMap[fileExtension] || "image/jpeg";

        croppedCanvas.toBlob((blob) => {
            if (!blob) {
                console.error("Failed to create cropped blob.");
                return;
            }

            let croppedFile = new File([blob], fileName, { type: mimeType });

            console.log("Cropped Image File:", croppedFile, "Size:", croppedFile.size);

            // Create blob URL
            let imageUrl = URL.createObjectURL(blob);

            // Set background on vertical preview
            let previewCard = document.getElementById("preview-card");
            previewCard.style.backgroundImage = `url(${imageUrl})`;
            previewCard.style.backgroundSize = "cover";
            previewCard.style.backgroundPosition = "center";
            previewCard.style.display = "block";

            // Set background on horizontal preview
            let horizontalCard = document.getElementById("horizontal-card");
            horizontalCard.style.backgroundImage = `url(${imageUrl})`;
            horizontalCard.style.backgroundSize = "cover";
            horizontalCard.style.backgroundPosition = "center";
            horizontalCard.style.display = "block";

            // Update file input
            let dataTransfer = new DataTransfer();
            dataTransfer.items.add(croppedFile);
            /* document.getElementById("mediaUploadBtn").files = dataTransfer.files;*/

            if (inputElement.id === "MediaUploadInput") {
                document.getElementById("MediaUploadInput").files = dataTransfer.files;

                document.getElementById("mediaUploadBtn").files = dataTransfer.files;
                document.getElementById("mediaUploadBtn").style.display = "block";
            } else if (inputElement.id === "thumbnailInput") {
                document.getElementById("thumbnailimage").files = dataTransfer.files;
            }

            // Hide modal and update UI
            document.getElementById("customModal").style.display = "none";
            document.getElementById("mediaUploadBtn").style.display = "block";
            document.getElementById("saveBtn").disabled = true;
        }, mimeType);
    }
}
function applyRotation(deg) {
    video.dataset.rotate = parseInt(video.dataset.rotate || 0) + deg;
}
function applyFlip(axis) {
    video.dataset[axis === "X" ? "scaleX" : "scaleY"] = parseInt(video.dataset[axis === "X" ? "scaleX" : "scaleY"]) === 1 ? -1 : 1;
}
function applyZoom(amount) {
    video.dataset.scale = Math.max(0.5, parseFloat(video.dataset.scale || 1) + amount);
}


//validation for image/video
document.getElementById("mediaUploadBtn").addEventListener("click", async function (event) {
    event.preventDefault(); // Prevent form submission
    let isValid = await validateMediaFile();
    if (!isValid) {
        console.log("Validation failed. Fix errors before uploading.");
    } else {
        alert("Media Uploaded Successfuly!!"); // Show popup
        console.log("Validation successful. Ready for upload.");
    }
});

async function validateMediaFile() {
    let fileInput = document.getElementById("MediaUploadInput"); // Corrected ID
    let thumbnailInput = document.getElementById("thumbnailimage");
    let fileError = document.getElementById("fileError");
    let thumbError = document.getElementById("thumbError");
    let fileNameInput = document.getElementById("MediaFileName"); // Hidden input for filename

    if (!fileInput || !fileInput.files || fileInput.files.length === 0) {
        fileError.textContent = "Please select a media file first!";
        fileError.style.display = "block";
        return false;
    }

    let file = fileInput.files[0];
    let thumbFile = thumbnailInput?.files?.[0]; // optional chaining
    let fileType = file.type.split("/")[0]; // "image" or "video"

    // ✅ Store filename in hidden input
    if (fileNameInput) {
        fileNameInput.value = file.name;
        console.log("Selected media filename:", file.name);
    }

    if (fileType !== "image" && fileType !== "video") {
        fileError.textContent = "Invalid media file type.";
        fileError.style.display = "block";
        return false;
    }

    if (fileType === "image") {
        if (file.size > 2 * 1024 * 1024) { // 2MB
            fileError.textContent = "Image size must be less than 2MB.";
            fileError.style.display = "block";
            setTimeout(() => { fileError.style.display = "none"; }, 5000);
            return false;
        }
    } else if (fileType === "video") {
        if (file.size > 10 * 1024 * 1024) {
            fileError.textContent = "Video size must be 10MB or less.";
            fileError.style.display = "block";
            setTimeout(() => { fileError.style.display = "none"; }, 5000);
            return false;
        }

        if (thumbFile) {
            let thumbType = thumbFile.type.split("/")[0];
            if (thumbType !== "image") {
                thumbError.textContent = "Thumbnail must be an image.";
                thumbError.style.display = "block";
                return false;
            }

            if (thumbFile.size > 40 * 1024) {
                thumbError.textContent = "Thumbnail size must be less than 40KB.";
                thumbError.style.display = "block";
                setTimeout(() => { thumbError.style.display = "none"; }, 5000);
                return false;
            }
        }
    }

    fileError.style.display = "none";
    thumbError.style.display = "none";
    document.getElementById("saveBtn").disabled = false;
    return true;
}


//async function validateMediaFile() {
//    let fileInput = document.getElementById("mediaUploadBtn"); // Use the updated file input
//    let thumbnailInput = document.getElementById("thumbnailimage");
//    let fileError = document.getElementById("fileError");
//    let thumbError = document.getElementById("thumbError");


//    if (!fileInput || !fileInput.files || fileInput.files.length === 0) {
//        fileError.textContent = "Please select a media file first!";
//        fileError.style.display = "block";
//        return false;
//    }

//    let file = fileInput.files[0];
//    let thumbFile = thumbnailInput.files[0];

//    let fileType = file.type.split("/")[0]; // "image" or "video"

//    if (fileType !== "image" && fileType !== "video") {
//        fileError.textContent = "Invalid media file type.";
//        fileError.style.display = "block";
//        return false;
//    }

//    if (fileType === "image") {
//        if (file.size > 2 * 1024 * 1024) { // 2MB
//            fileError.textContent = "Image size must be less than 2MB.";
//            fileError.style.display = "block";
//            setTimeout(() => { fileError.style.display = "none"; }, 5000);
//            return false;
//        }
//    } else if (fileType === "video") {
//        // ✅ Validate video size
//        if (file.size > 10 * 1024 * 1024) {
//            fileError.textContent = "Video size must be 10MB or less.";
//            fileError.style.display = "block";
//            setTimeout(() => { fileError.style.display = "none"; }, 5000);
//            return false;
//        }

//        // ✅ Thumbnail is optional, validate only if provided
//        if (thumbFile) {
//            let thumbType = thumbFile.type.split("/")[0];
//            if (thumbType !== "image") {
//                thumbError.textContent = "Thumbnail must be an image.";
//                thumbError.style.display = "block";
//                return false;
//            }

//            if (thumbFile.size > 40 * 1024) {
//                thumbError.textContent = "Thumbnail size must be less than 40KB.";
//                thumbError.style.display = "block";
//                setTimeout(() => { thumbError.style.display = "none"; }, 5000);
//                return false;
//            }
//        }
//    }

//    fileError.style.display = "none";
//    thumbError.style.display = "none";
//    document.getElementById("saveBtn").disabled = false;
//    return true;
//}


async function saveMediaFile() {
    let isValid = await validateMediaFile();
    if (!isValid) return null;

    let mediaFileInput = document.getElementById("mediaUploadBtn");
    let mediaFile = mediaFileInput.files[0];
    let thumbnailFileInput = document.getElementById("thumbnailimage");
    let thumbnailFile = thumbnailFileInput.files[0];

    if (!mediaFile) {
        console.error("No media file selected for upload.");
        return null;
    }

    let mediaFileType = mediaFile.type.split("/")[0];
    let username = document.getElementById("username")?.value;

    if (!username) {
        try {
            let response = await fetch("/RCSMessage/RCSTemplate/GetCurrentUserInfo");
            if (response.ok) {
                let data = await response.json();
                username = data.username;
            }
        } catch (error) {
            console.error("Failed to fetch username:", error);
        }
    }

    if (!username) {
        console.error("Username not found.");
        return null;
    }

    let formData = new FormData();
    formData.append("mediaFile", mediaFile);
    formData.append("fileType", mediaFileType);
    formData.append("username", username);
    formData.append("originalFileName", mediaFile.name);

    if (thumbnailFile) {
        formData.append("thumbnailFile", thumbnailFile);
    }

    try {
        let response = await fetch("/RCSMessage/RCSTemplate/UploadMedia", {
            method: "POST",
            body: formData
        });

        if (response.ok) {
            let result = await response.json();
            return {
                fileType: result.fileType || null,
                mediaUrl: result.mediaUrl || null,
                thumbnailUrl: result.thumbnailUrl || null
            };
        } else {
            console.error("Upload failed.");
            return null;
        }
    } catch (error) {
        console.error("Error during upload:", error);
        return null;
    }
}

//form validation
function validateForm() {
    let isValid = true;

    const agentIdInput = document.getElementById("agentid");
    const agentError = document.getElementById("agent");
    const selectedValue = agentIdInput.value.trim();
    const selectedOptionText = agentIdInput.options[agentIdInput.selectedIndex].text;

    // Example: list of agents who are not approved
    const unapprovedAgents = ["Agent123", "TestAgent"]; // Replace with actual logic or list from server

    if (selectedOptionText === "Data is not available") {
        agentError.style.display = "inline";
        agentError.textContent = "No agents available. Please try again later, or Please approve Agent.";
        isValid = false;
    }
    else if (!selectedValue) {
        agentError.style.display = "inline";
        agentError.textContent = "Please select an Agent.";
        isValid = false;
    }
    else if (unapprovedAgents.includes(selectedValue)) {
        agentError.style.display = "inline";
        agentError.textContent = "Please approve Agent.";
        isValid = false;
    }
    else {
        agentError.style.display = "none";
        agentError.textContent = "";
    }

    return isValid;
}

const formData = new FormData();
const cardImageMeta = [];
const cardMap = new Map(); // key: cardId, value: metadata object

async function saveMediaFilesFromCardImages(cardImages) {
    if (!Array.isArray(cardImages) || cardImages.length === 0) {
        console.warn("No cropped images available to upload.");
        return;
    }

    let username = document.getElementById("username")?.value;
    if (!username) {
        try {
            const response = await fetch("/RCSMessage/RCSTemplate/GetCurrentUserInfo");
            if (response.ok) {
                const data = await response.json();
                username = data.username;
            }
        } catch (error) {
            console.error("Failed to fetch username:", error);
        }
    }

    if (!username) {
        console.error("Username not found.");
        return;
    }

    cardImages.forEach(item => {
        const numericCardId = parseInt(item.cardId.replace(/\D/g, ""), 10);
        if (!cardMap.has(numericCardId)) {
            cardMap.set(numericCardId, { cardId: numericCardId });
        }

        const cardMeta = cardMap.get(numericCardId);

        if (item.type === 'image') {
            formData.append("mediaFiles", item.file);
            cardMeta.image = {
                name: item.name,
                fileType: "image"
            };
        } else if (item.type === 'video') {
            const videoKey = `videoFiles`;

            // Add video file
            if (item.video?.file) {
                formData.append(videoKey, item.video.file);
                cardMeta.video = {
                    name: item.video.name,
                    fileType: "video"
                };
            }

            // Add thumbnail file
            if (item.thumbnail?.file) {
                formData.append(videoKey, item.thumbnail.file);
                cardMeta.thumbnail = {
                    name: item.thumbnail.name,
                    fileType: "thumbnail"
                };
            }
        }

        cardMap.set(numericCardId, cardMeta);
    });

    const finalMetaList = Array.from(cardMap.values());
    console.log(`Total unique cards: ${finalMetaList.length}`);
    console.log(`Card metadata being sent:`, finalMetaList);

    formData.append("username", username);
    formData.append("cardImages", JSON.stringify(finalMetaList));

    try {
        const response = await fetch("/RCSMessage/RCSTemplate/UploadMediaList", {
            method: "POST",
            body: formData
        });

        if (response.ok) {
            const result = await response.json();
            console.log("✅ Upload successful:", result);
            return result;
        } else {
            const errorText = await response.text();
            console.error("❌ Upload failed:", errorText);
        }
    } catch (error) {
        console.error("❌ Error uploading files:", error);
    }
}

// Template Save
document.addEventListener("DOMContentLoaded", function () {
    document.getElementById("saveBtn").addEventListener("click", async function (event) {

        if (!validateForm()) {
            return; // Stop execution if form is invalid
        }

        var form = document.getElementById("myForm");

        // Check form validation
        let templateType = document.getElementById("TemplateType")?.value;
        let mediaSize = document.getElementById("MediaSize")?.value;
        let cardOrientationvalue = document.getElementById("CardOrientation")?.value;
        let cardAlignmentvalue = document.getElementById("CardAlignment")?.value;

        let mediaHeight = null;
        if (cardOrientationvalue === "1") { // 1 means VERTICAL
            if (mediaSize === "1") {
                mediaHeight = "MEDIUM";
            } else if (mediaSize === "2") {
                mediaHeight = "SHORT";
            } else if (mediaSize === "3") {
                mediaHeight = "TALL";
            }
        }

        let cardOrientation = null;
        if (cardOrientationvalue === "1") {
            cardOrientation = "VERTICAL";
        } else if (cardOrientationvalue === "2") {
            cardOrientation = "HORIZONTAL";
        }

        let cardAlignment = null;
        if (cardOrientation === "HORIZONTAL") {
            if (cardAlignmentvalue === "1") {
                cardAlignment = "LEFT";
            } else if (cardAlignmentvalue === "2") {
                cardAlignment = "RIGHT";
            }
        }

        let filePath = "";
        let fileType = "";

        let cardMedia = {
            fileType: fileType,
            filePath: filePath,
            mediaHeight: mediaHeight,
            cardOrientation: cardOrientation,
            cardAlignment: cardAlignment // only set when Horizontal
        };


        let cardTitle = "";
        let cardTitleVarValue = [];
        let cardDescription = "";
        let cardDescriptionVarValue = [];
        let textMessage = "";
        let textMessageVarValue = [];
        let suggestions = [];
        let cards = [];

        //if (templateType === "1") { // Rich Card

        //    let rawModel = window.templateModel;
        //    let modelData = typeof rawModel.component === "string" ? JSON.parse(rawModel.component) : rawModel.component || rawModel;

        //    let existingCardMedia = modelData?.cards?.[0]?.cardMedia;

        //    if (existingCardMedia) {
        //        // Reuse existing media
        //        cardMedia = {
        //            mediaHeight: existingCardMedia.mediaHeight,
        //            cardAlignment: existingCardMedia.cardAlignment || null,
        //            mediaType: existingCardMedia.mediaType,
        //            mediaUrl: existingCardMedia.mediaUrl,
        //            fileUrl: existingCardMedia.fileUrl || null
        //        };
        //    } else {
        //        // Upload new file
        //        const mediaResult = await saveMediaFile();
        //        if (!mediaResult) {
        //            alert("File upload failed. Please try again.");
        //            return;
        //        }

        //        const { fileType: uploadedType, mediaUrl } = mediaResult;

        //        fileType = uploadedType;
        //        cardMedia = {
        //            mediaHeight: mediaHeight,
        //            cardAlignment: cardAlignment,
        //            mediaType: uploadedType,
        //            mediaUrl: mediaUrl
        //        };
        //    }

        //    // Title & description
        //    cardTitle = (document.getElementById("textcard")?.value || "").replace(/\r/g, "").trim();
        //    cardDescription = (document.getElementById("CardDescription")?.value || "").replace(/\r/g, "").trim();

        //    // Title variables
        //    document.querySelectorAll("#variableContainer input[data-variable]").forEach(input => {
        //        const key = input.dataset.variable?.trim();
        //        const value = input.value?.trim() || "";
        //        if (key) cardTitleVarValue.push({ [key]: value });
        //    });

        //    // Description variables
        //    document.querySelectorAll("#descVariableContainer input[data-variable]").forEach(input => {
        //        const key = input.dataset.variable?.trim();
        //        const value = input.value?.trim() || "";
        //        if (key) cardDescriptionVarValue.push({ [key]: value });
        //    });

        //    // Suggestions
        //    document.querySelectorAll(".suggestion-form").forEach(suggestion => {
        //        let id = suggestion.getAttribute("data-id");
        //        let actionType = document.getElementById(`actionSelect-${id}`)?.value || "";
        //        let suggestionData = { id, actionType };

        //        if (actionType === "Reply") {
        //            suggestionData.text = document.getElementById(`replyText-${id}`)?.value || "";
        //            suggestionData.postback = document.getElementById(`replyPostback-${id}`)?.value || "";
        //        } else if (actionType === "OpenUrl") {
        //            suggestionData.text = document.getElementById(`urlText-${id}`)?.value || "";
        //            suggestionData.postback = document.getElementById(`urlPostback-${id}`)?.value || "";
        //            suggestionData.url = document.getElementById(`urlInput-${id}`)?.value || "";
        //        } else if (actionType === "Dial") {
        //            suggestionData.text = document.getElementById(`dialerText-${id}`)?.value || "";
        //            suggestionData.postback = document.getElementById(`dialerPostback-${id}`)?.value || "";
        //            suggestionData.phone = document.getElementById(`phone-${id}`)?.value || "";
        //        }

        //        suggestions.push(suggestionData);
        //    });

        //    cards.push({
        //        cardId: 1,
        //        cardMedia: cardMedia, // reused or freshly uploaded
        //        cardTitle: cardTitle,
        //        titleVariables: cardTitleVarValue,
        //        cardDescription: cardDescription,
        //        descVariables: cardDescriptionVarValue,
        //        suggestions: suggestions
        //    });
        //}





        if (templateType === "1") { // Rich Card

            let fileInput = document.getElementById("MediaUploadInput");
            let cardMedia = null;

            if (!fileInput || fileInput.files.length === 0) {
                // ✅ No new media uploaded — use existing media from model
                let rawModel = window.templateModel;
                let modelData = typeof rawModel.component === "string"
                    ? JSON.parse(rawModel.component)
                    : rawModel.component || rawModel;

                let existingCardMedia = modelData?.cards?.[0]?.cardMedia;

                if (existingCardMedia) {
                    cardMedia = {
                        mediaHeight: existingCardMedia.mediaHeight,
                        cardAlignment: existingCardMedia.cardAlignment || null,
                        mediaType: existingCardMedia.mediaType,
                        mediaUrl: existingCardMedia.mediaUrl,
                        fileUrl: existingCardMedia.fileUrl || null
                    };
                }
            } else {
                // ✅ New media uploaded — call saveMediaFile
                const mediaResult = await saveMediaFile();
                if (!mediaResult) {
                    alert("File upload failed. Please try again.");
                    return;
                }

                const { fileType: uploadedType, mediaUrl } = mediaResult;

                fileType = uploadedType;
                cardMedia = {
                    mediaHeight: mediaHeight,
                    cardAlignment: cardAlignment,
                    mediaType: uploadedType,
                    mediaUrl: mediaUrl
                };
            }


            //let rawModel = window.templateModel;
            //let modelData = typeof rawModel.component === "string"
            //    ? JSON.parse(rawModel.component)
            //    : rawModel.component || rawModel;

            //let existingCardMedia = modelData?.cards?.[0]?.cardMedia;

            //if (existingCardMedia) {
            //    cardMedia = {
            //        mediaHeight: existingCardMedia.mediaHeight,
            //        cardAlignment: existingCardMedia.cardAlignment || null,
            //        mediaType: existingCardMedia.mediaType,
            //        mediaUrl: existingCardMedia.mediaUrl,
            //        fileUrl: existingCardMedia.fileUrl || null
            //    };
            //} else {
            //    const mediaResult = await saveMediaFile();
            //    if (!mediaResult) {
            //        alert("File upload failed. Please try again.");
            //        return;
            //    }

            //    const { fileType: uploadedType, mediaUrl } = mediaResult;

            //    fileType = uploadedType;
            //    cardMedia = {
            //        mediaHeight: mediaHeight,
            //        cardAlignment: cardAlignment,
            //        mediaType: uploadedType,
            //        mediaUrl: mediaUrl
            //    };

            //}

            // Card title & description
            cardTitle = (document.getElementById("textcard")?.value || "").replace(/\r/g, "").trim();
            cardDescription = (document.getElementById("CardDescription")?.value || "").replace(/\r/g, "").trim();

            // Card title variables
            document.querySelectorAll("#variableContainer input[data-variable]").forEach(input => {
                const key = input.dataset.variable?.trim();
                const value = input.value?.trim() || "";
                if (key) cardTitleVarValue.push({ [key]: value });
            });

            // Card description variables
            document.querySelectorAll("#descVariableContainer input[data-variable]").forEach(input => {
                const key = input.dataset.variable?.trim();
                const value = input.value?.trim() || "";
                if (key) cardDescriptionVarValue.push({ [key]: value });
            });

            // Collect suggestions - remove invalid + prevent duplicates
            const uniqueKeys = new Set();

            document.querySelectorAll(".suggestion-form").forEach(suggestion => {
                const id = suggestion.getAttribute("data-id");
                const actionType = document.getElementById(`actionSelect-${id}`)?.value?.trim();

                // ✅ Skip if actionType is missing
                if (!actionType) return;

                // ✅ Create unique key for deduplication
                const key = `${id}-${actionType}`;
                if (uniqueKeys.has(key)) return;
                uniqueKeys.add(key);

                const suggestionData = { id, actionType };

                if (actionType === "Reply") {
                    suggestionData.text = document.getElementById(`replyText-${id}`)?.value?.trim() || "";
                    suggestionData.postback = document.getElementById(`replyPostback-${id}`)?.value?.trim() || "";

                    // Optional: skip empty replies
                    if (!suggestionData.text) return;

                } else if (actionType === "OpenUrl") {
                    suggestionData.text = document.getElementById(`urlText-${id}`)?.value?.trim() || "";
                    suggestionData.postback = document.getElementById(`urlPostback-${id}`)?.value?.trim() || "";
                    suggestionData.url = document.getElementById(`urlInput-${id}`)?.value?.trim() || "";

                    // Optional: skip incomplete
                    if (!suggestionData.text || !suggestionData.url) return;

                } else if (actionType === "Dial") {
                    suggestionData.text = document.getElementById(`dialerText-${id}`)?.value?.trim() || "";
                    suggestionData.postback = document.getElementById(`dialerPostback-${id}`)?.value?.trim() || "";
                    suggestionData.phone = document.getElementById(`phone-${id}`)?.value?.trim() || "";

                    // Optional: skip incomplete
                    if (!suggestionData.text || !suggestionData.phone) return;
                }

                suggestions.push(suggestionData);
            });

            // Push final card
            cards.push({
                cardId: 1,
                cardMedia: cardMedia,
                cardTitle: cardTitle,
                titleVariables: cardTitleVarValue,
                cardDescription: cardDescription,
                descVariables: cardDescriptionVarValue,
                suggestions: suggestions
            });
        }





        //if (templateType === "1") { // Rich Card
        //    const mediaResult = await saveMediaFile();
        //    if (!mediaResult) {
        //        alert("File upload failed. Please try again.");
        //        return;
        //    }


        //    const { fileType, mediaUrl, videoUrl, thumbnailUrl } = mediaResult;

        //    cardTitle = (document.getElementById("textcard")?.value || "").replace(/\r/g, "").trim();
        //    cardDescription = (document.getElementById("CardDescription")?.value || "").replace(/\r/g, "").trim();

        //    // Collect variables for title
        //    document.querySelectorAll("#variableContainer input[data-variable]").forEach(input => {
        //        const key = input.dataset.variable?.trim();
        //        const value = input.value?.trim() || "";
        //        if (key) {
        //            cardTitleVarValue.push({ [key]: value });
        //        }
        //    });

        //    // Collect variables for description
        //    document.querySelectorAll("#descVariableContainer input[data-variable]").forEach(input => {
        //        const key = input.dataset.variable?.trim();
        //        const value = input.value?.trim() || "";
        //        if (key) {
        //            cardDescriptionVarValue.push({ [key]: value });
        //        }
        //    });

        //        document.querySelectorAll(".suggestion-form").forEach(suggestion => {
        //            let id = suggestion.getAttribute("data-id");
        //            let actionType = document.getElementById(`actionSelect-${id}`)?.value || "";
        //            let suggestionData = { id, actionType };

        //            if (actionType === "Reply") {
        //                suggestionData.text = document.getElementById(`replyText-${id}`)?.value || "";
        //                suggestionData.postback = document.getElementById(`replyPostback-${id}`)?.value || "";
        //            } else if (actionType === "OpenUrl") {
        //                suggestionData.text = document.getElementById(`urlText-${id}`)?.value || "";
        //                suggestionData.postback = document.getElementById(`urlPostback-${id}`)?.value || "";
        //                suggestionData.url = document.getElementById(`urlInput-${id}`)?.value || "";
        //            } else if (actionType === "Dial") {
        //                suggestionData.text = document.getElementById(`dialerText-${id}`)?.value || "";
        //                suggestionData.postback = document.getElementById(`dialerPostback-${id}`)?.value || "";
        //                suggestionData.phone = document.getElementById(`phone-${id}`)?.value || "";
        //            }

        //            suggestions.push(suggestionData);
        //        });


        //    cards.push({
        //        cardId: 1,
        //        cardMedia: {
        //            mediaHeight: mediaHeight,
        //            cardAlignment: cardAlignment,
        //            mediaType: fileType,
        //            mediaUrl: mediaUrl,
        //            /*videoUrl: videoUrl,*/
        //            //thumbnailUrl: thumbnailUrl
        //        },
        //        cardTitle: cardTitle,
        //        titleVariables: cardTitleVarValue,
        //        cardDescription: cardDescription,
        //        descVariables: cardDescriptionVarValue,
        //        suggestions: suggestions
        //    });
        //}

        let observer = new MutationObserver(() => {
            updateCards(); // Update cards dynamically when changes happen
        });

        let mainCardContainer = document.getElementById("mainCard");
        if (mainCardContainer) {
            observer.observe(mainCardContainer, { childList: true, subtree: true });
        }
        if (templateType === "2") { // Multiple Dynamic Cards
            //updateCards();
            cards = []; // Reset to avoid duplicate entries

            // Upload all images and get the server response containing file paths
            const uploadResult = await saveMediaFilesFromCardImages(cardImages);
            const uploadedFilePaths = uploadResult || []; // Ensure it's an array, even if empty

            document.querySelectorAll("#mainCard .cards").forEach(card => {
                let cardId = card.id.replace("card", "").trim(); // Extract numeric cardId safely
                let cardTitleElement = document.getElementById(`textcard${cardId}`);
                let cardDescriptionElement = document.getElementById(`CardDescription${cardId}`);

                let cardTitle = cardTitleElement ? cardTitleElement.value.trim() : "";
                let cardDescription = cardDescriptionElement ? cardDescriptionElement.value.trim() : "";

                let titleVariables = [];
                document.querySelectorAll(`#cardvariableContainer${cardId} input[data-variable]`).forEach(input => {
                    const key = input.dataset.variable?.trim();
                    const value = input.value?.trim() || "";
                    if (key && value !== "") {
                        titleVariables.push({ [key]: value });
                    }
                });

                let descVariables = [];
                document.querySelectorAll(`#carddescVariableContainer${cardId} input[data-variable]`).forEach(input => {
                    const key = input.dataset.variable?.trim();
                    const value = input.value?.trim() || "";
                    if (key && value !== "") {
                        descVariables.push({ [key]: value });
                    }
                });

                // Get uploaded media path for current cardId from the uploadResult
                const uploadedFileInfo = uploadedFilePaths.find(fileInfo => fileInfo?.cardId === parseInt(cardId, 10));
                const mediaType = uploadedFileInfo?.mediaType || uploadedFileInfo?.image?.mediaType || uploadedFileInfo?.video?.mediaType || "";
                const imageFilePath = uploadedFileInfo?.mediaUrl || uploadedFileInfo?.image?.mediaUrl || uploadedFileInfo?.video?.mediaUrl || "";

                let suggestions = [];
                const suggestionContainers = document.querySelectorAll(`#suggCardContainer${cardId} .suggestion-form`);

                suggestionContainers.forEach(suggestionContainer => {
                    const suggestionUniqueId = suggestionContainer.getAttribute("data-id");  // This is uniqueId
                    const actionSelect = suggestionContainer.querySelector(`.actionSelect`);
                    const selectedAction = actionSelect.value;
                    let suggestionData = { actionType: selectedAction };

                    if (selectedAction === "Reply") {
                        suggestionData.text = suggestionContainer.querySelector(`#replyText-${cardId}-${suggestionUniqueId}`).value;
                        suggestionData.postback = suggestionContainer.querySelector(`#replyPostback-${cardId}-${suggestionUniqueId}`).value;
                    } else if (selectedAction === "OpenUrl") {
                        suggestionData.text = suggestionContainer.querySelector(`#urlText-${cardId}-${suggestionUniqueId}`).value;
                        suggestionData.postback = suggestionContainer.querySelector(`#urlPostback-${cardId}-${suggestionUniqueId}`).value;
                        suggestionData.url = suggestionContainer.querySelector(`#urlInput-${cardId}-${suggestionUniqueId}`).value;
                    } else if (selectedAction === "Dial") {
                        suggestionData.text = suggestionContainer.querySelector(`#dialerText-${cardId}-${suggestionUniqueId}`).value;
                        suggestionData.postback = suggestionContainer.querySelector(`#dialerPostback-${cardId}-${suggestionUniqueId}`).value;
                        suggestionData.phone = suggestionContainer.querySelector(`#phone-${cardId}-${suggestionUniqueId}`).value;
                    }

                    suggestions.push(suggestionData);
                });
                cards.push({
                    cardId: cardId,
                    cardMedia: {
                        mediaHeight: mediaHeight,
                        mediaType: mediaType,
                        mediaUrl: imageFilePath,
                        //videoUrl: videoFilePath,
                        //thumbnailUrl: thumbnailFilePath
                    },
                    cardTitle: cardTitle,
                    titleVariables: titleVariables,
                    cardDescription: cardDescription,
                    descVariables: descVariables,
                    suggestions: suggestions
                });

            });
        }


        if (templateType === "3") { // Text Message
            textMessage = document.getElementById("TextMessage")?.value || "";

            document.querySelectorAll("#textMessageVariableContainer input[data-variable]").forEach(input => {
                const key = input.dataset.variable?.trim();
                const value = input.value?.trim() || "";
                if (key) {
                    textMessageVarValue.push({ [key]: value });
                }
            });
            document.querySelectorAll(".suggestion-form").forEach(suggestion => {
                let id = suggestion.getAttribute("data-id");
                let actionType = document.getElementById(`actionSelect-${id}`)?.value || "";
                let suggestionData = { id, actionType };

                if (actionType === "Reply") { // Reply Action
                    suggestionData.text = document.getElementById(`replyText-${id}`)?.value || "";
                    suggestionData.postback = document.getElementById(`replyPostback-${id}`)?.value || "";
                } else if (actionType === "OpenUrl") { // URL Action
                    suggestionData.text = document.getElementById(`urlText-${id}`)?.value || "";
                    suggestionData.postback = document.getElementById(`urlPostback-${id}`)?.value || "";
                    suggestionData.url = document.getElementById(`urlInput-${id}`)?.value || "";
                } else if (actionType === "Dial") { // Dialer Action
                    suggestionData.text = document.getElementById(`dialerText-${id}`)?.value || "";
                    suggestionData.postback = document.getElementById(`dialerPostback-${id}`)?.value || "";
                    suggestionData.phone = document.getElementById(`phone-${id}`)?.value || "";
                }
                suggestions.push(suggestionData);
            });
        }

        let componentData = JSON.stringify({
            templateType: templateType,
            cardOrientation: cardOrientation,
            textMessage: templateType === "3" ? textMessage : "",
            textMessageVarValue: templateType === "3" ? textMessageVarValue : [],
            cards: (templateType === "2" || templateType === "1") ? cards : [],
            suggestions: (templateType === "3") ? suggestions : []
        });

        var formData = new FormData(form);
        formData.append("Component", componentData);
        $.ajax({
            type: "POST",
            url: "/RCSMessage/RCSTemplate/SaveTemplate",
            data: formData,
            processData: false,
            contentType: false,
            success: function (data) {
                if (data.success) {
                    Swal.fire({
                        icon: "success",
                        title: "Success!",
                        text: "Template saved successfully.",
                        confirmButtonColor: "#3085d6"
                    }).then(() => {
                        window.location.href = "/RCSMessage/RCSTemplate/Index";
                    });
                } else {
                    Swal.fire({
                        icon: "warning",
                        title: "Error",
                        text: data.message || "Please correct the highlighted errors.",
                        confirmButtonColor: "#d33"
                    });

                    if (data.errors) {
                        for (const key in data.errors) {
                            const errorElement = $("#" + key + "Error");
                            if (errorElement.length) {
                                errorElement.text(data.errors[key]).show();
                            }
                        }
                    }
                }
            },
            error: function (xhr, status, error) {
                console.error("Error:", error);
                Swal.fire({
                    icon: "error",
                    title: "Oops!",
                    text: "An error occurred while saving the template.",
                    confirmButtonColor: "#d33"
                });
            }
        });

        //$.ajax({
        //    type: "POST",
        //    url: "/RCSMessage/RCSTemplate/SaveTemplate",
        //    data: formData,
        //    processData: false, // Important when sending FormData
        //    contentType: false, // Important when sending FormData
        //    success: function (data) {
        //        if (data.success) {
        //            alert("Template saved successfully!");
        //            window.location.href = "/RCSMessage/RCSTemplate/Index";
        //        } else {
        //            alert(data.message || "Validation failed.");
        //            if (data.errors) {
        //                for (const key in data.errors) {
        //                    var errorElement = $("#" + key + "Error");
        //                    if (errorElement.length) {
        //                        errorElement.text(data.errors[key]).show();
        //                    }
        //                }
        //            }
        //        }
        //    },
        //    error: function (xhr, status, error) {
        //        console.error("Error:", error);
        //        alert("An error occurred while saving the template.");
        //    }
        //});
    });
});

//Reset btn page reload
document.getElementById("resetBtn").addEventListener("click", function () {
    location.reload(); // Reload the page
});

//footer set
document.addEventListener("DOMContentLoaded", function () {
    const templateType = document.getElementById("TemplateType");
    const modalFooter = document.querySelector(".modal-footers");

    function toggleFields() {
        if (templateType.value === "3") {
            modalFooter.style.marginTop = "135px"; // Apply margin when value is 3
        } else {
            modalFooter.style.marginTop = "25px"; // Apply margin when value is 1 or 2
        }
    }

    templateType.addEventListener("change", toggleFields);
    toggleFields(); // Initial check
});

//Edit Template
function OnEditActionClicked(rcsTemplateId) {
    try {
        let url = `/RCSMessage/RCSTemplate/AddEditTemplate${rcsTemplateId ? `?rcsTemplateId=${rcsTemplateId}` : ""}`;

        // Redirect to the URL
        window.location.href = url;

    } catch (error) {
        console.error("Error:", error);
    }
}

function OnDeleteActionClicked(id) {
    Swal.fire({
        title: 'Are you sure?',
        text: "Do you want to delete this Template?",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Confirm'
    }).then((result) => {
        if (result.isConfirmed) {
            DeleteTemplate(id);
        }
    });
}

function DeleteTemplate(id) {
    const url = '/RCSMessage/RCSTemplate/DeleteTemplate';
    let formData = {
        RCSTemplateId: id
    };

    $.post(url, formData, function (data) {
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        grid.reload();
    }).fail(function (error) {
        alert("Error: " + error);
    }).done(function () {
        location.reload(true);
    });
}
