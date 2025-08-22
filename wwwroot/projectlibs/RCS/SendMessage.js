// fetch template and template use textfield generate for varaibles in header and body
document.addEventListener("DOMContentLoaded", function () {
    const templateDropdown = document.getElementById("Template");
    const templateTypeDropdown = document.getElementById("TemplateType");
    const selectedAgentDropdown = document.getElementById("AgentDropdown");
    const templateDetailsContainer = document.querySelector(".template-details");

    function fetchTemplates() {
        const selectedType = templateTypeDropdown.value;
        const selectedAgent = selectedAgentDropdown.value;

        fetch(`/RCSMessage/RCSSendMessage/GetTemplateNames?templateType=${encodeURIComponent(selectedType)}&agentId=${encodeURIComponent(selectedAgent)}`)
            .then(response => {
                if (!response.ok) {
                    throw new Error("Network response was not ok");
                }
                return response.json();
            })
            .then(data => {
                const templateDropdown = document.getElementById("Template");
                templateDropdown.innerHTML = '<option value="">Select Template</option>';

                // ✅ Populate templates
                if (data && data.templates?.length > 0) {
                    data.templates.forEach((template) => {
                        const option = document.createElement("option");
                        option.value = template.id;
                        option.textContent = template.name;
                        templateDropdown.appendChild(option);
                    });
                }
                if (data.agentImageAndLogo) { // Check if the object itself exists
                    const agentImageFileName = data.agentImageAndLogo.agentImage;
                    const agentLogoFileName = data.agentImageAndLogo.agentLogo;

                    // ✅ Set Agent Background Image
                    if (agentImageFileName) {
                        const agentImageUrl = `/RCSMediaLib/AgentImage/${agentImageFileName}`;
                        const imageDiv = document.getElementById("agentImageDiv");
                        imageDiv.style.backgroundImage = `url('${agentImageUrl}')`;
                        imageDiv.style.backgroundSize = "cover";
                        imageDiv.style.backgroundPosition = "center";
                    }

                    // ✅ Set Agent Logo Image <img>
                    if (agentLogoFileName) {
                        const logoImg = document.getElementById("agentLogoImg");
                        logoImg.src = `/RCSMediaLib/AgentLogo/${agentLogoFileName}`;
                        logoImg.alt = "Agent Logo";
                    }
                }


                // ✅ Rebind select2
                $('#Template').select2({
                    placeholder: "Select Template",
                    allowClear: true,
                    width: "100%"
                });

                // ✅ Bind change event
                $('#Template').off('change').on('change', function () {
                    if (this.value) {
                        fetchTemplateDetails();

                        const selectedText = this.options[this.selectedIndex].text;
                        $(this).next('.select2-container').find('.select2-selection__rendered')
                            .text(selectedText);
                    }
                });
            })
            .catch((error) => {
                console.error("Error loading templates:", error);
            });
    }


    function fetchTemplateDetails() {
        const selectedTemplateName = templateDropdown.value;
        if (!selectedTemplateName) return;

        fetch(`/RCSMessage/RCSSendMessage/GetTemplateDetails?templateId=${eval(selectedTemplateName)}`)
            .then(response => response.json())
            .then(data => {
                let componentData = JSON.parse(data.component);
                window.templateType = data.templateType || 1;
                var cardTitle = "";
                var cardDescription = '';
                if (templateType === 1) {
                    cardTitle = componentData?.cards[0]?.cardTitle || "";
                    cardDescription = componentData?.cards[0]?.cardDescription || "";
                }
                //let cardTitle = componentData.cardTitle || "";
                //let cardDescription = componentData.cardDescription || "";
                let textMessage = componentData.textMessage || "";

                let templateId = data.rcsTemplateId || "";
                let cardOrientation = data.cardOrientation?.toString() || "";

                let extractVariables = (text) => {
                    let matches = text.match(/\{\{\d+\}\}/g) || [];
                    return { uniquePlaceholders: [...new Set(matches)] };
                };
                const mergeVariableArray = (arr) => arr.reduce((acc, obj) => ({ ...acc, ...obj }), {});

                let { uniquePlaceholders: uniqueTitlePlaceholders } = extractVariables(cardTitle);
                let { uniquePlaceholders: uniqueDescriptionPlaceholders } = extractVariables(cardDescription);
                let { uniquePlaceholders: uniqueTextMessagePlaceholders } = extractVariables(textMessage);

                let titleVariablesData = mergeVariableArray(componentData?.cards[0]?.titleVariables || []);
                let descriptionVariablesData = mergeVariableArray(componentData?.cards[0]?.descVariables || []);
                let textMessageVariablesData = mergeVariableArray(componentData.textMessageVarValue || []);

                let formattedDescription = cardDescription.split("\nVariables")[0];
                Object.keys(descriptionVariablesData).forEach(key => {
                    formattedDescription = formattedDescription.replace(new RegExp(key, "g"), descriptionVariablesData[key]);
                });
                let headerSection = document.querySelectorAll(".section")[0];
                let headerInputs = document.querySelector(".header-inputs");
                let bodySection = document.querySelectorAll(".section")[1];
                let buttonsSection = document.querySelectorAll(".section")[2];
                let bodyInputs = document.querySelector(".body-inputs");
                let suggestionsContainer = document.querySelector(".suggestions");
                let templateDetails = document.querySelector(".template-details");
                let cardsContainer = document.getElementById("cardsContainer");

                if (templateType === 1) {
                    headerSection.style.display = "block";
                    bodySection.style.display = "block";
                    buttonsSection.style.display = "block";
                    templateDetails.style.display = "block";
                    cardsContainer.style.display = "none";
                } else if (templateType === 2) {
                    buttonsSection.style.display = "none";
                    templateDetails.style.display = "none";
                    cardsContainer.style.display = "flex";
                } else if (templateType === 3) {
                    templateDetails.style.display = "block";
                    headerSection.style.display = "none";
                    bodySection.style.display = "block";
                    buttonsSection.style.display = "block";
                    cardsContainer.style.display = "none";
                }
                headerInputs.innerHTML = "";
                bodyInputs.innerHTML = "";
                suggestionsContainer.innerHTML = "";

                if (templateType === 1) {
                    uniqueTitlePlaceholders.forEach(placeholder => {
                        let input = document.createElement("input");
                        input.type = "text";
                        input.className = "input-field header-input";
                        input.dataset.placeholder = placeholder;
                        input.value = ''// titleVariablesData[placeholder] || '';
                        var variableName = titleVariablesData[placeholder] || '';
                        input.placeholder = `Enter value for ${variableName}`;

                        input.addEventListener("input", () => {
                            let titleVars = componentData.cardTitleVarValue?.reduce((acc, obj) => ({ ...acc, ...obj }), {}) || {};
                            titleVars[placeholder] = input.value;
                            componentData.cards[0].titleVariables = [titleVars]; // 👈 directly assign to cards[0]

                            //titleVars[placeholder] = input.value;
                            //componentData.cardTitleVarValue = [titleVars];
                            processComponentData(componentData, window.templateType, cardOrientation);
                        });

                        headerInputs.appendChild(input);
                    });

                    uniqueDescriptionPlaceholders.forEach(placeholder => {
                        let input = document.createElement("input");
                        input.type = "text";
                        input.className = "input-field body-input";
                        input.dataset.placeholder = placeholder;
                        input.value = '';// descriptionVariablesData[placeholder] || '';
                        var variableName = descriptionVariablesData[placeholder] || '';
                        input.placeholder = `Enter value for ${variableName}`;
                        input.addEventListener("input", () => {
                            //let descVars = componentData.cardDescriptionVarValue?.reduce((acc, obj) => ({ ...acc, ...obj }), {}) || {};
                            //descVars[placeholder] = input.value;
                            //componentData.cardDescriptionVarValue = [descVars];
                            let descVars = componentData.cards[0].descVariables?.reduce((acc, obj) => ({ ...acc, ...obj }), {}) || {};
                            descVars[placeholder] = input.value;
                            componentData.cards[0].descVariables = [descVars];

                            processComponentData(componentData, window.templateType, cardOrientation);
                        });

                        bodyInputs.appendChild(input);
                    });

                    if (componentData.cards && componentData.cards.length > 0 && Array.isArray(componentData.cards[0].suggestions)) {
                        componentData.cards[0].suggestions.forEach(suggestion => {
                            let buttonItem = document.createElement("div");
                            buttonItem.className = "button-item";
                            // Text
                            let textGroup = document.createElement("div");
                            let textLabel = document.createElement("label");
                            textLabel.innerText = "Text:";
                            let textInput = document.createElement("input");
                            textInput.type = "text";
                            textInput.value = suggestion.text;
                            textInput.readOnly = true;
                            textGroup.appendChild(textLabel);
                            textGroup.appendChild(textInput);
                            buttonItem.appendChild(textGroup);

                            // URL or Phone
                            if (suggestion.actionType === "OpenUrl") {
                                let urlGroup = document.createElement("div");
                                let urlLabel = document.createElement("label");
                                urlLabel.innerText = "URL:";
                                let urlInput = document.createElement("input");
                                urlInput.type = "text";
                                urlInput.value = suggestion.url || "";
                                urlInput.readOnly = true;
                                urlGroup.appendChild(urlLabel);
                                urlGroup.appendChild(urlInput);
                                buttonItem.appendChild(urlGroup);
                            } else if (suggestion.actionType === "Dial") {
                                let phoneGroup = document.createElement("div");
                                let phoneLabel = document.createElement("label");
                                phoneLabel.innerText = "Call:";
                                let phoneInput = document.createElement("input");
                                phoneInput.type = "text";
                                phoneInput.value = suggestion.phone || "";
                                phoneInput.readOnly = true;
                                phoneGroup.appendChild(phoneLabel);
                                phoneGroup.appendChild(phoneInput);
                                buttonItem.appendChild(phoneGroup);
                            }

                            suggestionsContainer.appendChild(buttonItem);
                        });
                    }
                }
                if (templateType === 3) {
                    uniqueTextMessagePlaceholders.forEach(placeholder => {
                        let input = document.createElement("input");
                        input.type = "text";
                        input.className = "input-field body-input";
                        input.dataset.placeholder = placeholder;
                        input.value = '';// textMessageVariablesData[placeholder] || '';
                        var variableName = textMessageVariablesData[placeholder] || '';
                        input.placeholder = `Enter value for ${variableName}`;
                        input.addEventListener("input", () => {
                            let textVars = componentData.textMessageVarValue?.reduce((acc, obj) => ({ ...acc, ...obj }), {}) || {};
                            textVars[placeholder] = input.value;
                            componentData.textMessageVarValue = [textVars];
                            processComponentData(componentData, window.templateType, cardOrientation);
                        });
                        bodyInputs.appendChild(input);
                    });


                    componentData.suggestions.forEach(suggestion => {
                        let buttonItem = document.createElement("div");
                        buttonItem.className = "button-item";
                        // Text
                        let textGroup = document.createElement("div");
                        let textLabel = document.createElement("label");
                        textLabel.innerText = "Text:";
                        let textInput = document.createElement("input");
                        textInput.type = "text";
                        textInput.value = suggestion.text;
                        textInput.readOnly = true;
                        textGroup.appendChild(textLabel);
                        textGroup.appendChild(textInput);
                        buttonItem.appendChild(textGroup);

                        // URL or Phone
                        if (suggestion.actionType === "OpenUrl") {
                            let urlGroup = document.createElement("div");
                            let urlLabel = document.createElement("label");
                            urlLabel.innerText = "URL:";
                            let urlInput = document.createElement("input");
                            urlInput.type = "text";
                            urlInput.value = suggestion.url || "";
                            urlInput.readOnly = true;
                            urlGroup.appendChild(urlLabel);
                            urlGroup.appendChild(urlInput);
                            buttonItem.appendChild(urlGroup);
                        } else if (suggestion.actionType === "Dial") {
                            let phoneGroup = document.createElement("div");
                            let phoneLabel = document.createElement("label");
                            phoneLabel.innerText = "Call:";
                            let phoneInput = document.createElement("input");
                            phoneInput.type = "text";
                            phoneInput.value = suggestion.phone || "";
                            phoneInput.readOnly = true;
                            phoneGroup.appendChild(phoneLabel);
                            phoneGroup.appendChild(phoneInput);
                            buttonItem.appendChild(phoneGroup);
                        }

                        suggestionsContainer.appendChild(buttonItem);
                    });
                }

                if (templateType === 2) {
                    cardsContainer.innerHTML = "";

                    componentData.cards.forEach((card, index) => {
                        let cardDiv = document.createElement("div");
                        cardDiv.className = "card-item";
                        cardDiv.innerHTML = `<h3 class="text-info" >Card ${index + 1}</h3><hr class="card-divider">`;

                        let { uniquePlaceholders: titlePlaceholders } = extractVariables(card.cardTitle);
                        let { uniquePlaceholders: descPlaceholders } = extractVariables(card.cardDescription);

                        let titleVars = mergeVariableArray(card.titleVariables || []);
                        let descVars = mergeVariableArray(card.descVariables || []);

                        if (titlePlaceholders.length > 0) {
                            let titleContainer = document.createElement("div");
                            titleContainer.className = "title-container";
                            let headerText = document.createElement("div");
                            headerText.innerText = "Header Variable";
                            headerText.className = "header-text";
                            titleContainer.appendChild(headerText);

                            titlePlaceholders.forEach(placeholder => {
                                let input = document.createElement("input");
                                input.type = "text";
                                input.className = "input-fields body-input";
                                input.dataset.placeholder = placeholder;
                                input.value = '';
                                var variableName = titleVars[placeholder] || '';
                                input.placeholder = `Enter value for ${variableName}`;

                                input.addEventListener("input", () => {
                                    titleVars[placeholder] = input.value;
                                    componentData.cards[index].titleVariables = [titleVars];
                                    processComponentData(componentData, window.templateType, cardOrientation);
                                });

                                titleContainer.appendChild(input);
                            });

                            cardDiv.appendChild(titleContainer);
                        }

                        if (descPlaceholders.length > 0) {
                            let bodyContainer = document.createElement("div");
                            bodyContainer.className = "body-container";
                            let bodyText = document.createElement("div");
                            bodyText.innerText = "Body Variable";
                            bodyText.className = "body-text";
                            bodyContainer.appendChild(bodyText);

                            descPlaceholders.forEach(placeholder => {
                                let input = document.createElement("input");
                                input.type = "text";
                                input.className = "input-fields body-input";
                                input.dataset.placeholder = placeholder;
                                input.value = '';
                                var variableName = descVars[placeholder] || '';
                                input.placeholder = `Enter value for ${variableName}`;
                                input.addEventListener("input", () => {
                                    descVars[placeholder] = input.value;
                                    componentData.cards[index].descVariables = [descVars];
                                    processComponentData(componentData, window.templateType, cardOrientation);
                                });

                                bodyContainer.appendChild(input);
                            });

                            cardDiv.appendChild(bodyContainer);
                        }

                        // 🟢 Add card-level suggestions preview
                        if (Array.isArray(card.suggestions)) {
                            card.suggestions.forEach(suggestion => {

                                let buttonItem = document.createElement("div");
                                buttonItem.className = "button-item";

                                let hasContent = false; // flag to check if any content added

                                // ✅ Common Text field (always shown)
                                if (suggestion.text) {
                                    let textGroup = document.createElement("div");
                                    let textLabel = document.createElement("label");
                                    textLabel.innerText = "Text:";
                                    let textInput = document.createElement("input");
                                    textInput.type = "text";
                                    textInput.value = suggestion.text;
                                    textInput.readOnly = true;
                                    textGroup.appendChild(textLabel);
                                    textGroup.appendChild(textInput);
                                    buttonItem.appendChild(textGroup);
                                    hasContent = true;
                                }

                                // ✅ Conditional: URL
                                if (suggestion.actionType === "OpenUrl") {
                                    let urlGroup = document.createElement("div");
                                    let urlLabel = document.createElement("label");
                                    urlLabel.innerText = "URL:";
                                    let urlInput = document.createElement("input");
                                    urlInput.type = "text";
                                    urlInput.value = suggestion.url || "";
                                    urlInput.readOnly = true;
                                    urlGroup.appendChild(urlLabel);
                                    urlGroup.appendChild(urlInput);
                                    buttonItem.appendChild(urlGroup);
                                    hasContent = true;
                                }

                                // ✅ Conditional: Phone
                                if (suggestion.actionType === "Dial") {
                                    let phoneGroup = document.createElement("div");
                                    let phoneLabel = document.createElement("label");
                                    phoneLabel.innerText = "Call:";
                                    let phoneInput = document.createElement("input");
                                    phoneInput.type = "text";
                                    phoneInput.value = suggestion.phone || "";
                                    phoneInput.readOnly = true;
                                    phoneGroup.appendChild(phoneLabel);
                                    phoneGroup.appendChild(phoneInput);
                                    buttonItem.appendChild(phoneGroup);
                                    hasContent = true;
                                }

                                // ✅ Add to parent only if there's content
                                if (hasContent) {
                                    cardDiv.appendChild(buttonItem);
                                }

                                //let buttonItem = document.createElement("div");
                                //buttonItem.className = "button-item";

                                //let hasContent = false; // flag to check if any content added

                                //if (suggestion.actionType === "Reply" && suggestion.text) {
                                //    let replyGroup = document.createElement("div"); // ✅ group div
                                //    let replyLabel = document.createElement("label");
                                //    replyLabel.innerText = "Reply:";
                                //    let replyInput = document.createElement("input");
                                //    replyInput.type = "text";
                                //    replyInput.value = suggestion.text;
                                //    replyInput.readOnly = true;
                                //    replyGroup.appendChild(replyLabel);
                                //    replyGroup.appendChild(replyInput);
                                //    buttonItem.appendChild(replyGroup);
                                //    hasContent = true;
                                //}

                                //if (suggestion.actionType === "OpenUrl" && suggestion.text) {
                                //    let urlGroup = document.createElement("div"); // ✅ group div
                                //    let urlLabel = document.createElement("label");
                                //    urlLabel.innerText = "URL:";
                                //    let urlInput = document.createElement("input");
                                //    urlInput.type = "text";
                                //    urlInput.value = suggestion.url || "";
                                //    urlInput.readOnly = true;
                                //    urlGroup.appendChild(urlLabel);
                                //    urlGroup.appendChild(urlInput);
                                //    buttonItem.appendChild(urlGroup);
                                //    hasContent = true;
                                //}

                                //if (suggestion.actionType === "Dial" && suggestion.text) {
                                //    let phoneGroup = document.createElement("div");
                                //    let phoneLabel = document.createElement("label");
                                //    phoneLabel.innerText = "Call:";
                                //    let phoneInput = document.createElement("input");
                                //    phoneInput.type = "text";
                                //    phoneInput.value = suggestion.phone || "";
                                //    phoneInput.readOnly = true;
                                //    phoneGroup.appendChild(phoneLabel);
                                //    phoneGroup.appendChild(phoneInput);
                                //    buttonItem.appendChild(phoneGroup);
                                //    hasContent = true;
                                //}

                                //if (hasContent) {
                                //    cardDiv.appendChild(buttonItem);
                                //}
                            });
                        }


                        cardsContainer.appendChild(cardDiv);
                    });
                }

                processComponentData(componentData, window.templateType, cardOrientation);
            })
            .catch(() => alert("Error loading template details"));
    }

    // privew mobile
    function processComponentData(componentData, templateType, cardOrientation) {
        const allCardContainer = document.querySelector(".allcard-container");
        const verticalCard = document.querySelector(".vertical-card");
        const horizontalCard = document.querySelector(".horizontal-card");
        const orientation = cardOrientation?.toString();

        const mergeVars = (varArray) => varArray.reduce((acc, obj) => ({ ...acc, ...obj }), {});
        const replaceWithNamedBraces = (text, vars) => {
            return text.replace(/\{\{\d+\}\}/g, (match) => vars[match] ? `${vars[match]}` : match);
        };
        const replaceNewLinesWithBr = (text) => text ? text.replace(/\n/g, "<br>") : "";

        // Initially hide all containers
        if (allCardContainer) allCardContainer.style.display = "none";
        if (verticalCard) verticalCard.style.display = "none";
        if (horizontalCard) horizontalCard.style.display = "none";

        // Clear existing content only if we are about to display something in allCardContainer
        if (templateType === 2 && allCardContainer) allCardContainer.innerHTML = "";

        if (templateType === 2) {
            allCardContainer.style.display = "flex";
            const cards = componentData.cards || [];

            cards.forEach((cardData, cardIndex) => {

                const titleVars = mergeVars(cardData.titleVariables || []);
                const descVars = mergeVars(cardData.descVariables || []);

                const rawTitle = cardData.cardTitle || componentData.cardTitle || "";
                const rawDesc = cardData.cardDescription || componentData.cardDescription || "";

                const finalTitle = replaceNewLinesWithBr(replaceWithNamedBraces(rawTitle, titleVars));
                let finalDesc = '';
                try {
                    if (rawDesc)
                        finalDesc = replaceNewLinesWithBr(replaceWithNamedBraces(rawDesc, descVars));
                } catch (e) { }

                const mediaUrl = cardData.cardMedia?.mediaUrl || componentData.mediaUrl || "";
                const mediaType = (cardData.cardMedia?.mediaType || "").toLowerCase();

                const card = document.createElement("div");
                card.classList.add("allcard");

                // Define media style based on mediaHeight
                let mediaStyle = "";
                const mediaHeight = (cardData.cardMedia?.mediaHeight || "").toUpperCase();
                if (mediaHeight === "MEDIUM") {
                    mediaStyle = "width: 100%; max-width: 300px;";
                } else if (mediaHeight === "SHORT") {
                    mediaStyle = "width: 100%; max-width: 200px;";
                } else if (mediaHeight === "TALL") {
                    mediaStyle = "width: 100%; max-width: 300px; height: 400px; object-fit: cover;";
                } else {
                    mediaStyle = "width: 100%; max-width: 300px;"; // default
                }

                // MEDIA RENDERING
                let mediaHtml = "";
                if (mediaType === "video" && mediaUrl) {
                    mediaHtml = `
            <video class="card-video" controls style="${mediaStyle}">
                <source src="${mediaUrl}" type="video/mp4" />
                Your browser does not support the video tag.
            </video>
        `;
                } else if (mediaType === "image" && mediaUrl) {
                    mediaHtml = `
            <img src="${mediaUrl}" class="card-image" onerror="this.style.display='none'" style="${mediaStyle} display: block;" />
        `;
                } else {
                    mediaHtml = `
            <div style="text-align: center; color: gray;">No media available</div>
        `;
                }

                card.innerHTML = `
        <div class="media-wrapper" style="${mediaStyle} position: relative;">
            ${mediaHtml}
        </div>
        <div class="allcard-content">
            <h4>${finalTitle}</h4>
            <p>${finalDesc}</p>
        </div>
        <div class="allcard-buttons"></div>
    `;

                // append card to DOM (you must be doing this somewhere, example below)
                document.querySelector(".allcard-container")?.appendChild(card);
                // SUGGESTIONS LOGIC
                const cardButtonsDiv = card.querySelector(".allcard-buttons");
                (cardData.suggestions || componentData.suggestions || []).forEach((suggestion, index, array) => {
                    const button = document.createElement("button");

                    let iconHTML = "";
                    let buttonText = "";

                    if (suggestion.actionType === "Reply") {
                        iconHTML = "💬";
                        buttonText = suggestion.text || "";
                    } else if (suggestion.actionType === "OpenUrl") {
                        iconHTML = "🌐";
                        buttonText = suggestion.text || "";
                    } else if (suggestion.actionType === "Dial") {
                        iconHTML = "📞";
                        buttonText = suggestion.text || "";
                    } else {
                        buttonText = "Unknown Action";
                    }

                    button.innerHTML = `<span class="icon">${iconHTML}</span> ${buttonText}`;
                    button.style.pointerEvents = "none";
                    button.style.cursor = "default";

                    cardButtonsDiv.appendChild(button);

                    if (index < array.length - 1) {
                        const line = document.createElement("hr");
                        line.style.width = "80%";
                        line.style.margin = "4px auto";
                        cardButtonsDiv.appendChild(line);
                    }
                });

                allCardContainer.appendChild(card);
            });
        }

        else if (templateType === 1) {
            const titleVars = mergeVars(
                (componentData.cards && componentData.cards.length > 0 && componentData.cards[0].titleVariables) ||
                componentData.cardTitleVarValue || []
            );

            const descVars = mergeVars(
                (componentData.cards && componentData.cards.length > 0 && componentData.cards[0].descVariables) ||
                componentData.cardDescriptionVarValue || []
            );

            const rawTitle = (componentData.cards && componentData.cards.length > 0 && componentData.cards[0].cardTitle) ||
                componentData.cardTitle;

            const rawDesc = (componentData.cards && componentData.cards.length > 0 && componentData.cards[0].cardDescription) ||
                componentData.cardDescription;

            const filePath = (componentData.cards && componentData.cards.length > 0 && componentData.cards[0].cardMedia?.mediaUrl) ||
                componentData.filePath || "";

            const finalTitle = replaceNewLinesWithBr(replaceWithNamedBraces(rawTitle, titleVars));
            //const finalDesc = replaceNewLinesWithBr(replaceWithNamedBraces(rawDesc, descVars));
            var finalDesc = '';
            try {
                if (rawDesc)
                    finalDesc = replaceNewLinesWithBr(replaceWithNamedBraces(rawDesc, descVars));

            } catch (e) {

            }

            if (orientation === "1") {
                if (verticalCard) {
                    verticalCard.style.display = "block";
                    verticalCard.style.margin = "0 auto";

                    const mediaContainer = verticalCard.querySelector(".media-container");
                    const cardText = verticalCard.querySelector(".card-text");
                    const cardButtons = verticalCard.querySelector(".card-buttons");

                    if (mediaContainer) {
                        const cardMedia = componentData.cards[0]?.cardMedia || {};
                        const mediaType = cardMedia.mediaType?.toLowerCase();
                        const mediaUrl = cardMedia.mediaUrl || "";

                        if (mediaType === "video" && mediaUrl) {
                            mediaContainer.innerHTML = `
            <video class="card-video" controls style="width: 100%; max-height: 300px;">
                <source src="${mediaUrl}" type="video/mp4" />
                Your browser does not support the video tag.
            </video>
        `;
                        } else if (mediaType === "image" && mediaUrl) {
                            mediaContainer.innerHTML = `
            <img src="${mediaUrl}" class="card-image" onerror="this.style.display='none'" style="width: 100%;" />
        `;
                        } else {
                            mediaContainer.innerHTML = `
            <div style="text-align: center; color: gray;">No media available</div>
        `;
                        }
                    }



                    if (cardText) {
                        cardText.style.display = "block";
                        cardText.innerHTML = `
                        <h4 style="font-size: 14px;">${finalTitle}</h4>
                        <p style="font-size: 11px;">${finalDesc}</p>
                    `;
                    }

                    if (cardButtons && componentData.cards[0].suggestions && Array.isArray(componentData.cards[0].suggestions)) {
                        const card = componentData.cards[0]; // Assign card properly

                        cardButtons.style.display = "flex";
                        cardButtons.innerHTML = "";
                        cardButtons.style.flexDirection = "column";
                        cardButtons.style.alignItems = "center";

                        card.suggestions.forEach((suggestion, i, array) => {
                            const buttonDiv = document.createElement("div");
                            buttonDiv.style.display = "flex";
                            buttonDiv.style.alignItems = "center";
                            buttonDiv.style.justifyContent = "center";
                            buttonDiv.style.marginBottom = "5px";

                            const icon = document.createElement("span");
                            icon.style.marginRight = "8px";
                            icon.style.color = "blue";

                            if (suggestion.actionType === "Reply") icon.innerHTML = "💬";
                            else if (suggestion.actionType === "OpenUrl") icon.innerHTML = "🌐";
                            else if (suggestion.actionType === "Dial") icon.innerHTML = "📞";

                            const buttonText = document.createElement("span");
                            buttonText.textContent = suggestion.text;

                            buttonDiv.appendChild(icon);
                            buttonDiv.appendChild(buttonText);
                            cardButtons.appendChild(buttonDiv);

                            if (i < array.length - 1) {
                                const line = document.createElement("hr");
                                line.style.width = "80%";
                                line.style.margin = "5px 0";
                                cardButtons.appendChild(line);
                            }
                        });
                    }

                }
            }

            else if (orientation === "2" && filePath) {
                if (horizontalCard) {
                    horizontalCard.style.display = "block";
                    horizontalCard.style.margin = "0 auto";

                    const cardInner = horizontalCard.querySelector(".card-inner");
                    const mediaContainer = horizontalCard.querySelector(".media-container");
                    const cardText = horizontalCard.querySelector(".card-text");
                    const cardButtons = horizontalCard.querySelector(".card-buttons");

                    if (mediaContainer) {
                        mediaContainer.innerHTML = `<img src="${filePath}" alt="Card Image">`;

                        // ✅ Apply order-2 if alignment is RIGHT (from your JSON: "RIGHT")
                        const alignment = componentData.cards?.[0]?.cardMedia.cardAlignment?.toString()?.toUpperCase();
                        if (alignment === "RIGHT" || alignment === "2") {
                            mediaContainer.classList.add("order-2");
                        } else {
                            mediaContainer.classList.remove("order-2");
                        }
                    }

                    if (cardText) {
                        const finalTitle = componentData.cards[0].cardTitle || "";
                        const finalDesc = (componentData.cards[0].cardDescription || "").replace(/\n/g, "<br>");
                        cardText.innerHTML = `
                <h4>${finalTitle}</h4>
                <p>${finalDesc}</p>
            `;
                    }

                    if (
                        cardButtons &&
                        componentData.cards &&
                        componentData.cards.length > 0 &&
                        Array.isArray(componentData.cards[0].suggestions)
                    ) {
                        const suggestions = componentData.cards[0].suggestions;
                        cardButtons.innerHTML = "";

                        suggestions.forEach((suggestion, index, array) => {
                            const buttonDiv = document.createElement("div");

                            const icon = document.createElement("span");
                            icon.style.color = "blue";
                            icon.style.fontSize = "18px";
                            icon.style.marginRight = "6px";

                            if (suggestion.actionType === "Reply") icon.innerHTML = "💬";
                            else if (suggestion.actionType === "OpenUrl") icon.innerHTML = "🌐";
                            else if (suggestion.actionType === "Dial") icon.innerHTML = "📞";

                            const buttonText = document.createElement("span");
                            buttonText.textContent = suggestion.text;

                            buttonDiv.appendChild(icon);
                            buttonDiv.appendChild(buttonText);
                            cardButtons.appendChild(buttonDiv);

                            if (index < array.length - 1) {
                                const line = document.createElement("hr");
                                cardButtons.appendChild(line);
                            }
                        });
                    }
                }
            }


        }

        else if (templateType === 3) {
            if (!verticalCard) {
                console.error("Vertical card not found");
                return;
            }

            const textMessageVars = mergeVars(componentData.textMessageVarValue || []);
            const rawTextMessage = componentData.textMessage;
            const finalTextMessage = replaceNewLinesWithBr(replaceWithNamedBraces(rawTextMessage, textMessageVars));

            verticalCard.style.margin = "0";
            verticalCard.style.display = "block";

            const mediaContainer = verticalCard.querySelector(".media-container");
            const cardText = verticalCard.querySelector(".card-text");
            const cardButtons = verticalCard.querySelector(".card-buttons");

            if (mediaContainer) mediaContainer.style.display = "none";

            if (cardText) {
                cardText.style.display = "block";
                cardText.innerHTML = `
                <p style="font-size: 14px;">${finalTextMessage}</p>
            `;
            }

            if (cardButtons && componentData.suggestions) {
                cardButtons.style.display = "flex";
                cardButtons.innerHTML = "";
                cardButtons.style.flexDirection = "column";
                cardButtons.style.alignItems = "center";

                componentData.suggestions.forEach((suggestion, index, array) => {
                    const buttonDiv = document.createElement("div");
                    buttonDiv.style.display = "flex";
                    buttonDiv.style.alignItems = "center";
                    buttonDiv.style.justifyContent = "center";
                    buttonDiv.style.marginBottom = "5px";

                    const icon = document.createElement("span");
                    icon.style.marginRight = "8px";
                    icon.style.color = "blue";

                    if (suggestion.actionType === "Reply") icon.innerHTML = "💬";
                    else if (suggestion.actionType === "OpenUrl") icon.innerHTML = "🌐";
                    else if (suggestion.actionType === "Dial") icon.innerHTML = "📞";

                    const buttonText = document.createElement("span");
                    buttonText.textContent = suggestion.text;

                    buttonDiv.appendChild(icon);
                    buttonDiv.appendChild(buttonText);
                    cardButtons.appendChild(buttonDiv);

                    if (index < array.length - 1) {
                        const line = document.createElement("hr");
                        line.style.width = "80%";
                        line.style.margin = "5px 0";
                        cardButtons.appendChild(line);
                    }
                });
            }
        }
    }

    templateTypeDropdown.addEventListener("change", fetchTemplates);
    selectedAgentDropdown.addEventListener("change", fetchTemplates);
    fetchTemplates();
});

// textfield convert to coumn name 

async function handleMediaUpload(event) {
    const file = event.target.files[0];
    if (!file) return;

    const templateDropdown = document.getElementById("Template");
    const templateTypeDropdown = document.getElementById("TemplateType");

    const selectedTemplateName = templateDropdown.value;
    const selectedTemplateType = templateTypeDropdown.value;

    if (!selectedTemplateName) {
        alert("Please select a template before uploading.");
        event.target.value = ""; // Reset file input
        return;
    }
    try {
        const templateResponse = await fetch(`/RCSMessage/RCSSendMessage/GetTemplateDetails?templateId=${encodeURIComponent(selectedTemplateName)}`);
        if (!templateResponse.ok) throw new Error("Failed to fetch template details");
        const templateData = await templateResponse.json();
        const templateId = templateData.rcsTemplateId || "";

        let componentData;
        try {
            componentData = typeof templateData.component === 'string'
                ? JSON.parse(templateData.component)
                : templateData.component || {};
        } catch (e) {
            console.error("Failed to parse component data:", e);
            componentData = templateData.component || {};
        }

        const variableMap = {};
        let titleVariables = [], descriptionVariables = [], textMessageVariables = [], cardVariables = [];

        if (selectedTemplateType === "1" && componentData.cards?.length > 0) {
            const card = componentData.cards[0];
            if (card.cardTitle && card.titleVariables) {
                titleVariables = extractPlaceholders(card.cardTitle);
                titleVariables.forEach(ph => card.titleVariables.forEach(v => {
                    if (v[ph]) {
                        variableMap[ph] = v[ph];
                        variableMap[`title_${ph}`] = v[ph];
                    }
                }));
            }
            if (card.cardDescription && card.descVariables) {
                descriptionVariables = extractPlaceholders(card.cardDescription);
                descriptionVariables.forEach(ph => card.descVariables.forEach(v => {
                    if (v[ph]) {
                        variableMap[`desc_${ph}`] = v[ph];
                    }
                }));
            }
        } else if (selectedTemplateType === "2" && Array.isArray(componentData.cards)) {
            componentData.cards.forEach((card, index) => {
                const cardId = card.cardId || index.toString();
                let cardTitleVars = [], cardDescVars = [];

                if (card.cardTitle && card.titleVariables) {
                    cardTitleVars = extractPlaceholders(card.cardTitle);
                    cardTitleVars.forEach(ph => card.titleVariables.forEach(v => {
                        if (v[ph]) variableMap[`${cardId}_title_${ph}`] = v[ph];
                    }));
                }

                if (card.cardDescription && card.descVariables) {
                    cardDescVars = extractPlaceholders(card.cardDescription);
                    cardDescVars.forEach(ph => card.descVariables.forEach(v => {
                        if (v[ph]) variableMap[`${cardId}_desc_${ph}`] = v[ph];
                    }));
                }

                cardVariables.push({ cardId, titleVars: cardTitleVars, descVars: cardDescVars });
            });
        } else if (selectedTemplateType === "3" && componentData.textMessage) {
            textMessageVariables = extractPlaceholders(componentData.textMessage);
            if (Array.isArray(componentData.textMessageVarValue)) {
                textMessageVariables.forEach(ph => componentData.textMessageVarValue.forEach(v => {
                    if (v[ph]) variableMap[ph] = v[ph];
                }));
            }
        }

        function extractPlaceholders(text) {
            return text?.match(/\{\{\d+\}\}/g) || [];
        }


        const deleteBtn = document.getElementById("deleteFile");
        const countNumbersSpan = document.getElementById("CountNumbers");

        if (deleteBtn) deleteBtn.style.display = "none";

        const formData = new FormData();
        formData.append("file", file);
        formData.append("templateId", templateId);
        formData.append("templateName", selectedTemplateName);
        formData.append("templateType", selectedTemplateType);

        const response = await fetch(`/RCSMessage/RCSSendMessage/UploadFile`, {
            method: "POST",
            body: formData
        });

        if (!response.ok) throw new Error(`Server error: ${response.statusText}`);

        const result = await response.json();
        if (!result?.columnNames) throw new Error("Invalid response format");
        //if (!result?.columnNames || !result?.allData) throw new Error("Invalid response format");

        window.uploadedData = result;

        let totalNumberCount = 0;

        //result.columnNames.forEach(column => {
        //    const value = row[column]?.toString().trim() || "";
        //    if ((/^(\+\d{1,3})?\d{10,}$/).test(value)) totalNumberCount++;
        //});


        //result.allData.forEach(row => {

        //});

        const getVariableValue = (keyId, cardId = "", inputType = "") =>
            cardId && inputType ? variableMap[`${cardId}_${inputType}_${keyId}`] || "" : variableMap[keyId] || "";

        const createVariableDropdown = (placeholder, containerClass, cardId = "") => {
            const value = getVariableValue(placeholder, cardId, containerClass);
            const select = document.createElement("select");
            select.className = `form-select dropdown-input-${containerClass}`;

            select.dataset.placeholder = placeholder;
            if (cardId) {
                select.dataset.cardId = cardId;
                select.dataset.inputType = containerClass;
            }

            const placeholderOption = document.createElement("option");
            placeholderOption.value = "";
            placeholderOption.textContent = `Select a column (${placeholder})`;
            placeholderOption.disabled = true;
            placeholderOption.selected = true;
            select.appendChild(placeholderOption);

            result.columnNames.forEach(column => {
                const option = document.createElement("option");
                option.value = column;
                option.textContent = column;
                select.appendChild(option);
            });

            select.addEventListener("change", () => {
                const selectedColumn = select.value;
                const { placeholder, inputType: type = containerClass, cardId = "" } = select.dataset;

                let originalValue = "";
                if (cardId && type === "title") originalValue = variableMap[`${cardId}_title_${placeholder}`] || "";
                else if (cardId && type === "desc") originalValue = variableMap[`${cardId}_desc_${placeholder}`] || "";
                else if (type === "header") originalValue = variableMap[`title_${placeholder}`] || variableMap[placeholder] || "";
                else if (type === "desc" || type === "body") originalValue = variableMap[`desc_${placeholder}`] || variableMap[placeholder] || "";

                const variableKey = cardId && type ? `${cardId}_${type}_${placeholder}` : placeholder;

                window.variableMap = window.variableMap || {};
                window.variableMap[variableKey] = selectedColumn;

                const changeEvent = new CustomEvent('variableSelectionChanged', {
                    detail: { type, placeholder, cardId, selectedColumn, originalValue, variableKey }
                });
                document.dispatchEvent(changeEvent);
            });

            return select;
        };


        if (selectedTemplateType === "1") {
            // Cleanup previous dropdowns and restore placeholder inputs
            document.querySelectorAll(".header-input, select.dropdown-input-header").forEach((el, i) => {
                const parent = el.parentNode;
                // If it's a select, replace with new input
                if (el.tagName === "SELECT") {
                    const input = document.createElement("input");
                    input.type = "text";
                    input.className = "header-input";
                    parent.replaceChild(input, el);
                }
            });

            document.querySelectorAll(".body-input, select.dropdown-input-body").forEach((el, i) => {
                const parent = el.parentNode;
                if (el.tagName === "SELECT") {
                    const input = document.createElement("input");
                    input.type = "text";
                    input.className = "body-input";
                    parent.replaceChild(input, el);
                }
            });

            // Recreate dropdowns based on new column data
            document.querySelectorAll(".header-input").forEach((el, i) => {
                if (i < titleVariables.length) {
                    const select = createVariableDropdown(titleVariables[i], "header");
                    el.parentNode.replaceChild(select, el);
                }
            });

            document.querySelectorAll(".body-input").forEach((el, i) => {
                if (i < descriptionVariables.length) {
                    const select = createVariableDropdown(descriptionVariables[i], "body");
                    el.parentNode.replaceChild(select, el);
                }
            });
        }
        else if (selectedTemplateType === "2") {
            const cardsContainer = document.getElementById("cardsContainer");
            if (cardsContainer) {
                const cardElements = cardsContainer.querySelectorAll(".card-item");

                cardElements.forEach((cardElement, cardIndex) => {
                    // Clean up existing selects in title container
                    const titleInputs = cardElement.querySelector(".title-container")?.querySelectorAll(".body-input, select.dropdown-input-title") || [];
                    Array.from(titleInputs).forEach((el) => {
                        const parent = el.parentNode;
                        if (el.tagName === "SELECT") {
                            const input = document.createElement("input");
                            input.type = "text";
                            input.className = "body-input";
                            parent.replaceChild(input, el);
                        }
                    });

                    // Clean up existing selects in body container
                    const descInputs = cardElement.querySelector(".body-container")?.querySelectorAll(".body-input, select.dropdown-input-desc") || [];
                    Array.from(descInputs).forEach((el) => {
                        const parent = el.parentNode;
                        if (el.tagName === "SELECT") {
                            const input = document.createElement("input");
                            input.type = "text";
                            input.className = "body-input";
                            parent.replaceChild(input, el);
                        }
                    });
                });

                // Now recreate dropdowns using cardVariables data
                cardVariables.forEach((card, cardIndex) => {
                    if (cardIndex < cardElements.length) {
                        const cardElement = cardElements[cardIndex];

                        // Replace title inputs with dropdowns
                        const newTitleInputs = cardElement.querySelector(".title-container")?.querySelectorAll(".body-input") || [];
                        Array.from(newTitleInputs).forEach((el, i) => {
                            if (i < card.titleVars.length) {
                                const select = createVariableDropdown(card.titleVars[i], "title", card.cardId);
                                el.parentNode.replaceChild(select, el);
                            }
                        });

                        // Replace desc inputs with dropdowns
                        const newDescInputs = cardElement.querySelector(".body-container")?.querySelectorAll(".body-input") || [];
                        Array.from(newDescInputs).forEach((el, i) => {
                            if (i < card.descVars.length) {
                                const select = createVariableDropdown(card.descVars[i], "desc", card.cardId);
                                el.parentNode.replaceChild(select, el);
                            }
                        });
                    }
                });
            }
        }
        else if (selectedTemplateType === "3") {
            // Cleanup previous dropdowns and restore input fields
            document.querySelectorAll(".body-input, select.dropdown-input-body").forEach((el) => {
                const parent = el.parentNode;
                if (el.tagName === "SELECT") {
                    const input = document.createElement("input");
                    input.type = "text";
                    input.className = "body-input";
                    parent.replaceChild(input, el);
                }
            });

            // Recreate dropdowns with new variables
            document.querySelectorAll(".body-input").forEach((el, i) => {
                if (i < textMessageVariables.length) {
                    const select = createVariableDropdown(textMessageVariables[i], "body");
                    el.parentNode.replaceChild(select, el);
                }
            });
        }


        window.variableMap = { ...variableMap };

        document.addEventListener('variableSelectionChanged', (event) => {
            const { type, placeholder, cardId, selectedColumn, originalValue, variableKey } = event.detail;
            console.log("Variable selection changed globally:", {
                type,
                placeholder,
                cardId,
                selectedColumn,
                originalValue,
                variableKey,
                currentVariables: {
                    ...(type === "header" ? { [`header_${placeholder}`]: originalValue } : {}),
                    ...(type === "desc" || type === "body" ? { [`desc_${placeholder}`]: originalValue } : {}),
                    [placeholder]: originalValue
                }
            });
        });

        if (deleteBtn) deleteBtn.style.display = "block";
    } catch (error) {
        console.error("Error during upload:", error);
        alert(`Error uploading file: ${error.message}`);
        const deleteBtn = document.getElementById("deleteFile");
        if (deleteBtn) deleteBtn.style.display = "block";
    }
}

// Bind to input change
document.getElementById("MediaUpload").addEventListener("change", handleMediaUpload);

// show excelfile upload data
document.getElementById("showdata").addEventListener("click", function (event) {
    event.preventDefault(); // Prevent default action

    if (!window.uploadedData || !window.uploadedData.allData) {
        alert("No data available. Please upload a file first.");
        return;
    }

    const data = window.uploadedData.allData;
    const columns = window.uploadedData.columnNames;

    const tableHead = document.getElementById("modalTableHead");
    const tableBody = document.getElementById("modalTableBody");

    // Clear existing content
    tableHead.innerHTML = "";
    tableBody.innerHTML = "";

    // Create table headers
    let headerRow = "<tr>";
    columns.forEach(col => {
        headerRow += `<th>${col}</th>`;
    });
    headerRow += "</tr>";
    tableHead.innerHTML = headerRow;

    // Create table rows
    data.forEach(row => {
        let rowHTML = "<tr>";
        columns.forEach(col => {
            rowHTML += `<td>${row[col] || ""}</td>`;
        });
        rowHTML += "</tr>";
        tableBody.innerHTML += rowHTML;
    });

    console.log("Modal populated with data.");

    // Manually show the modal
    const dataModal = new bootstrap.Modal(document.getElementById("dataModal"));
    dataModal.show();
});


let totalNumberCount = 0;
let totalSelectedContacts = 0;
let excelNumbers = [];
let enteredNumbers = new Set();

// Function to count and validate phone numbers
//function countPhoneNumbers(text) {
//    if (!text) return 0;
//    const numbers = text.split(',').map(n => n.trim()).filter(n => n);
//    const phonePattern = /^(\+\d{1,3})?\d{10}$/;
//    return numbers.filter(n => phonePattern.test(n)).length;
//}


// Listen for changes in the text area to update the count
function countPhoneNumbers(text) {
    if (!text) return 0;

    // Split by comma, newline, space, or tab
    const numbers = text
        .split(/[\s,]+/) // split by comma, space, tab, or newline
        .map(n => n.trim())
        .filter(n => n);

    const phonePattern = /^(\+\d{1,3})?\d{10}$/;
    return numbers.filter(n => phonePattern.test(n)).length;
}
document.getElementById("textNumbers").addEventListener("blur", function () {
    let inputField = this;

    // Split by new lines, trim each line, and remove empty lines
    let numbers = inputField.value
        .split(/\r?\n/)
        .map(line => line.trim())
        .filter(line => line !== "");

    // Join by comma and update the field
    inputField.value = numbers.join(",");

    updateTotalCount(); // Call your custom function if needed
});

$("#MediaUpload").on("click", function () {
    $("#textNumbers").hide();
});


//function updateTotalCount() {
//    const text = document.getElementById("textNumbers").value;
//    const count = countPhoneNumbers(text);
//    document.getElementById("CountNumbers").innerText = count;
//}

// Update count on input
document.getElementById("textNumbers").addEventListener("input", updateTotalCount);
// Excel file upload handler
function onExcelFileChange(event) {
    const file = event.target.files[0];
    if (!file) return;

    const reader = new FileReader();
    reader.readAsArrayBuffer(file);

    reader.onload = function (e) {
        const data = new Uint8Array(e.target.result);
        const workbook = XLSX.read(data, { type: "array" });
        let columns = [];
        let allNumbers = [];
        workbook.SheetNames.forEach((sheetName) => {
            const sheet = workbook.Sheets[sheetName];
            const rows = XLSX.utils.sheet_to_json(sheet, { header: 1 });
            if (rows.length > 0) {
                columns = rows[0]; // Header row
                for (let i = 1; i < rows.length; i++) {
                    const firstColumnValue = rows[i][0]; // First column of the i-th row

                    if (firstColumnValue) {
                        const value = firstColumnValue.toString().trim();
                        const phonePattern = /(^\+\d{1,3})?\d{10,}$/;

                        if (value.match(phonePattern)) {
                            allNumbers.push(value);
                        }
                    }
                }
            }


            //if (rows.length > 0) {
            //    columns = rows[0]; // Header row

            //    for (let i = 1; i < rows.length; i++) {
            //        rows[i].forEach((cell) => {
            //            if (cell) {
            //                const value = cell.toString().trim();
            //                const phonePattern = /(^\+\d{1,3})?\d{10,}$/;
            //                if (value.match(phonePattern)) {
            //                    allNumbers.push(value);
            //                }
            //            }
            //        });
            //    }
            //}
        });

        // Store and display numbers
        excelNumbers = allNumbers;
        totalNumberCount = allNumbers.length;

        const numberDropdown = document.getElementById("number");
        numberDropdown.innerHTML = "";
        columns.forEach((col) => {
            const option = document.createElement("option");
            option.value = col;
            option.textContent = col;
            numberDropdown.appendChild(option);
        });

        if (columns.length > 0) {
            numberDropdown.value = columns[0];
        }
        document.getElementById("number").parentElement.style.display = "block";
        document.getElementById("showdata").style.display = "block";

        //numberDropdown.parentElement.style.display = "block";
        //document.getElementById("showdata").style.display = "block";
        document.getElementById("clearFile").style.display = "block";

        updateTotalCount();
        document.getElementById("fileError").style.display = "none";
    };

    reader.onerror = function () {
        const fileError = document.getElementById("fileError");
        fileError.textContent = "Error reading file.";
        fileError.style.display = "block";
    };
}
document.getElementById("MediaUpload").addEventListener("change", onExcelFileChange);

// Initially hide the number field, show data button, and clear button
document.getElementById("number").parentElement.style.display = "none";
document.getElementById("showdata").style.display = "none";

document.getElementById("clearFile").style.display = "none";

document.addEventListener('DOMContentLoaded', () => {
    const clearFileButton = document.getElementById("clearFile");
    if (clearFileButton) {
        clearFileButton.addEventListener("click", (e) => {
            e.preventDefault(); // Prevent default form submission
            clearFileAndReset();
        });
    } else {
        console.error("Error: #clearFile button not found in the DOM.");
    }
});
function clearFileAndReset() {
    try {
        console.log("Clear button clicked!");

        // Reset file input
        const mediaUpload = document.getElementById("MediaUpload");
        if (mediaUpload) {
            const newInput = mediaUpload.cloneNode(true);
            newInput.value = "";

            const parent = mediaUpload.parentNode;
            parent.replaceChild(newInput, mediaUpload);

            // ✅ Attach the original handleMediaUpload function
            const newMediaUpload = document.getElementById("MediaUpload");
            if (newMediaUpload) {
                newMediaUpload.addEventListener("change", handleMediaUpload);
                newMediaUpload.addEventListener("change", onExcelFileChange);
            }
        }

        if (Array.isArray(excelNumbers)) excelNumbers = [];       // Clear Excel numbers
        if (enteredNumbers instanceof Set) enteredNumbers.clear(); // Clear manually entered numbers
        totalSelectedContacts = 0;
        // Reset CountNumbers
        const countSpan = document.getElementById("CountNumbers");
        if (countSpan) countSpan.textContent = "0";

        updateTotalCount();

        // Clear header and body inputs
        const headerInputs = document.querySelector(".header-inputs");
        if (headerInputs) headerInputs.innerHTML = "";

        const bodyInputs = document.querySelector(".body-inputs");
        if (bodyInputs) bodyInputs.innerHTML = "";

        // Clear suggestion buttons
        const suggestionButtons = document.querySelector(".suggestions");
        if (suggestionButtons) suggestionButtons.innerHTML = "";

        // Clear and hide number dropdown
        const numberSelect = document.getElementById("number");
        if (numberSelect) {
            numberSelect.innerHTML = "";
            const container = numberSelect.closest(".numberSelect");
            if (container) container.style.display = "none";
        }

        // Reset the textarea content and show it
        const textNumbers = document.getElementById("textNumbers");
        if (textNumbers) {
            textNumbers.style.display = "block"; // Ensure it's visible
        }

        // Hide "Show Data" button
        document.getElementById("showdata").style.display = "none";

        // Clear card container for multiple cards (templateType 2)
        const cardsContainer = document.getElementById("cardsContainer");
        if (cardsContainer && window.templateType === 2) {
            cardsContainer.innerHTML = "";

            const componentData = window.lastLoadedComponentData;
            if (componentData?.cards) {
                componentData.cards.forEach((card, index) => {
                    const cardDiv = document.createElement("div");
                    cardDiv.className = "card-item";
                    cardDiv.innerHTML = `<h3>Card ${index + 1}</h3><hr class="card-divider">`;
                    cardsContainer.appendChild(cardDiv);
                });
            }
        }

        // Hide file action buttons
        ["deleteFile", "clearFile"].forEach(id => {
            const btn = document.getElementById(id);
            if (btn) btn.style.display = "none";
        });

        // Reset global state
        if (window) {
            window.uploadedData = null;
            window.variableMap = {};
        }

    } catch (error) {
        console.error("Error in clearFileAndReset:", error);
        alert("An error occurred while resetting the form. Please try again.");
    }
}

// group list show
$(document).ready(function () {
    $('#selectgroup').on('show.bs.modal', function () {
        loadGroups();
    });

    // Detect input change and trigger search
    $('#FilterGroupName').on('input', function () {
        loadGroups();
    });

    function loadGroups() {
        const groupName = document.getElementById('FilterGroupName').value;
        const url = '/RCSMessage/RCSSendMessage/GroupList';

        $.get(url, { GroupName: groupName }, function (data) {
            $('#divGroup').html(data);
            attachPagerEvents(loadGroups);
            restoreCheckedGroups(); // Re-check selected groups
        });
    }
});

// Ensure checkboxes remain checked when the modal reloads
function restoreCheckedGroups() {
    selectedGroupIds.forEach(groupId => {
        let checkbox = document.getElementById(groupId);
        if (checkbox) {
            checkbox.checked = true;
        }
    });
}

// Handle pagination correctly
function attachPagerEvents(loadFunction) {
    $('.mvc-grid-pager button').off('click').on('click', function () {
        var page = $(this).data('page');
        if (page) {
            loadFunction(page);
        }
    });
    $('.mvc-grid-pager-rows').off('change').on('change', function () {
        loadFunction();
    });
}

// Track selected groups
let selectedGroupIds = [];
let selectedGroupNames = [];
let selectedTotalContacts = [];


// Function to handle group selection
function onSelectGroupCheckbox(checkbox, totalContacts) {
    const isChecked = checkbox.checked;
    const groupId = parseInt(checkbox.id); // Ensure it's an integer
    const groupName = $(checkbox).closest('tr').find('td:nth-child(2)').text();
    totalContacts = parseInt(totalContacts);

    if (isChecked) {
        if (!selectedGroupIds.includes(groupId)) {
            totalSelectedContacts += totalContacts;
            selectedGroupIds.push(groupId);
            selectedGroupNames.push(groupName);
            selectedTotalContacts.push(totalContacts);

            $.ajax({
                type: "POST",
                url: '/RCSMessage/RCSSendMessage/GetGroup', // Adjust if needed
                data: { groupId: groupId }, // Send as form data (not JSON string)
                success: function (response) {
                    console.log("Group numbers received:", response.numbers);
                },
                error: function () {
                    console.error("Failed to fetch group contacts");
                }
            });
        }
    } else {
        const index = selectedGroupIds.indexOf(groupId);
        if (index > -1) {
            totalSelectedContacts -= totalContacts;
            selectedGroupIds.splice(index, 1);
            selectedGroupNames.splice(index, 1);
            selectedTotalContacts.splice(index, 1);
        }
    }
    /* updateTotalCount();*/
    updateSelectedGroupList();
}

// Function to update selected group list
function updateSelectedGroupList() {
    $('#groupList').empty();
    totalSelectedContacts = 0; // Reset before recalculating

    for (let i = 0; i < selectedGroupIds.length; i++) {
        totalSelectedContacts += Number(selectedTotalContacts[i]); // Sum the contacts

        $('#groupList').append(`
            <li id="group-${selectedGroupIds[i]}">
                <span> ${selectedGroupNames[i]} ( ${selectedTotalContacts[i]} ) </span>
                <button class="remove-group" onclick="removeGroupOrFile(null,'${selectedGroupIds[i]}', ${selectedTotalContacts[i]})">
                    <i class="fa fa-trash-o text-danger mr-1"></i>
                </button>
            </li>
        `);
    }

    updateTotalCount(); // This uses totalSelectedContacts correctly
}


// Function to remove a group from selection
//function removeGroupOrFile(fileName, groupId, totalContactsToRemove) {
//    Swal.fire({
//        title: 'Are you sure, You want to remove this group?',
//        text: "You won't be able to revert this!",
//        icon: 'warning',
//        showCancelButton: true,
//        confirmButtonColor: 'var(--ar-primary)',
//        cancelButtonColor: 'var(--ar-danger)',
//        confirmButtonText: 'Yes, delete it!'
//    }).then((result) => {
//        if (result.isConfirmed) {
//            totalSelectedContacts -= totalContactsToRemove;

//            const index = selectedGroupIds.indexOf(groupId);
//            if (index > -1) {
//                selectedGroupIds.splice(index, 1);
//                selectedGroupNames.splice(index, 1);
//                selectedTotalContacts.splice(index, 1);
//            }

//            $(`#group-${groupId}`).remove();
//            $(`#file-${fileName}`).remove();

//            // ❌ Remove this line:
//            // $('#CountNumbers').text(totalSelectedContacts);

//            // ✅ Only call this
//            updateTotalCount();
//        }
//    });
//}

function removeGroupOrFile(fileName, groupId, totalContactsToRemove) {
    Swal.fire({
        title: 'Are you sure you want to remove this group?',
        text: "You won't be able to revert this!",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Yes, delete it!'
    }).then((result) => {
        if (result.isConfirmed) {
            // 🔄 Call the server to delete the group
            $.ajax({
                url: '/Groups/DeleteGroup', // ✅ update this URL to your controller/action
                method: 'POST',
                data: {
                    fileName: fileName,
                    groupId: groupId
                },
                success: function (response) {
                    // Only after successful deletion, update UI

                    totalSelectedContacts -= totalContactsToRemove;

                    const index = selectedGroupIds.indexOf(groupId);
                    if (index > -1) {
                        selectedGroupIds.splice(index, 1);
                        selectedGroupNames.splice(index, 1);
                        selectedTotalContacts.splice(index, 1);
                    }

                    $(`#group-${groupId}`).remove();
                    $(`#file-${fileName}`).remove();

                    updateTotalCount();

                    Swal.fire('Deleted!', 'The group has been removed.', 'success');
                },
                error: function (xhr) {
                    Swal.fire('Error', 'Could not delete the group. Please try again.', 'error');
                }
            });
        }
    });
}



function updateTotalCount() {
    // Count numbers from textareafv 
    const textNumbers = document.getElementById("textNumbers").value;
    const textAreaCount = countPhoneNumbers(textNumbers);

    // Count manually entered numbers
    const manualCount = enteredNumbers?.size || 0;

    // Count from selected contact groups
    const groupCount = totalSelectedContacts || 0;

    // Count from uploaded Excel file
    const excelCount = Array.isArray(excelNumbers) ? excelNumbers.length : 0;

    // Total = text area + manual entries + group selections + Excel numbers
    const totalCount = textAreaCount + manualCount + groupCount + excelCount;

    // Update display
    document.getElementById("CountNumbers").textContent = totalCount;
}

//schedule click event
document.getElementById("ScheduleNow").addEventListener("change", function () {
    let scheduleFields = document.getElementById("scheduleFields");

    scheduleFields.style.display = this.checked ? "block" : "none";
});

function validateAndShowModal() {
    var formElement = $('form')[0];
    if (!formElement) {
        console.error("Form element not found.");
        return;
    }
    var formData = new FormData(formElement);

    var headerData = {};
    var bodyData = {};
    var cardData = [];

    var templateDropDown = document.getElementById("Template");
    var templateId = templateDropDown.value;
    var templateName = templateDropDown.options[templateDropDown.selectedIndex].text;
    if (!templateName) {
        alert("Please select a template.");
        templateDropDown.focus();
        return false;
    }

    var agentDropDown = document.getElementById("AgentDropdown");
    var agentId = agentDropDown.value;
    var agentName = agentDropDown.options[agentDropDown.selectedIndex].text;
    if (!agentName) {
        alert("Please select a template.");
        agentDropDown.focus();
        return false;
    }


    var templateTypeDropdown = document.getElementById("TemplateType");
    var selectedTemplateType = templateTypeDropdown ? templateTypeDropdown.value : "";

    var isMediaUploaded = window.uploadedData && window.uploadedData.columnNames && window.uploadedData.allData;

    // Collect header inputs
    $(".header-inputs select, .header-inputs input").each(function () {
        var placeholder = $(this).data("placeholder");
        if (placeholder) {
            if (isMediaUploaded && selectedTemplateType === "1" && $(this).is("select")) {
                // If media uploaded and TemplateType is 1, use selected column
                headerData[placeholder] = $(this).val() || "";
            } else {
                // Otherwise, use text input value
                headerData[placeholder] = $(this).val() || "";
            }
        }
    });

    // Collect body inputs
    $(".body-inputs select, .body-inputs input").each(function () {
        var placeholder = $(this).data("placeholder");
        if (placeholder) {
            if (isMediaUploaded && selectedTemplateType === "1" && $(this).is("select")) {
                bodyData[placeholder] = $(this).val() || "";
            } else {
                bodyData[placeholder] = $(this).val() || "";
            }
        }
    });

    // Collect card inputs
    var cardsContainer = document.getElementById("cardsContainer");
    if (cardsContainer) {
        cardData = [];
        var cardElements = cardsContainer.querySelectorAll(".card-item");

        for (var i = 0; i < cardElements.length; i++) {
            var cardElement = cardElements[i];
            var currentCardData = {
                cardId: "card-" + (i + 1),
                headerData: {},
                bodyData: {}
            };

            // Header
            var titleContainer = cardElement.querySelector(".title-container");
            if (titleContainer) {
                var titleInputs = titleContainer.querySelectorAll("select, input");
                for (var j = 0; j < titleInputs.length; j++) {
                    var input = titleInputs[j];
                    var placeholder = input.getAttribute("data-placeholder");
                    if (placeholder) {
                        if (isMediaUploaded && selectedTemplateType === "1" && input.tagName === "SELECT") {
                            currentCardData.headerData[placeholder] = input.value || "";
                        } else {
                            currentCardData.headerData[placeholder] = input.value || "";
                        }
                    }
                }
            }

            // Body
            var bodyContainer = cardElement.querySelector(".body-container");
            if (bodyContainer) {
                var bodyInputs = bodyContainer.querySelectorAll("select, input");
                for (var k = 0; k < bodyInputs.length; k++) {
                    var input = bodyInputs[k];
                    var placeholder = input.getAttribute("data-placeholder");
                    if (placeholder) {
                        if (isMediaUploaded && selectedTemplateType === "1" && input.tagName === "SELECT") {
                            currentCardData.bodyData[placeholder] = input.value || "";
                        } else {
                            currentCardData.bodyData[placeholder] = input.value || "";
                        }
                    }
                }
            }

            cardData.push(currentCardData);
        }
    }
    // Attach payload



    formData.append("RCSMessageType", selectedTemplateType);
    formData.append("headerData", JSON.stringify(headerData));
    formData.append("bodyData", JSON.stringify(bodyData));
    formData.append("cardData", JSON.stringify(cardData));
    formData.append("RCSTemplateId", templateId);
    formData.append("TemplateName", templateName);
    formData.append("AgentID", agentId);
    formData.append("AgentName", agentName);
    const IsScheduleCampaign = document.getElementById("ScheduleNow").checked;
    const ScheduleDateTime = document.getElementById("scheduleDateTime").value;
    const ISRemoveDuplicate = document.getElementById("RemoveDuplicate").checked;
    const IsRemoveBlackList = document.getElementById("RemoveBlackList").checked;
    formData.append("IsScheduleCampaign", IsScheduleCampaign);
    formData.append("ScheduleDateTime", ScheduleDateTime);
    formData.append("ISRemoveDuplicate", ISRemoveDuplicate);
    formData.append("IsRemoveBlackList", IsRemoveBlackList);


    try {
        var number = document.getElementById("number");
        var numberColumn = number ? number.value : "";
        formData.append("MobileColumnName", numberColumn);
    } catch (e) { }
    // AJAX Call
    $.ajax({
        url: '/RCSMessage/RCSSendMessage/ValidateForm',
        method: 'POST',
        data: formData,
        contentType: false,
        processData: false,
        success: function (response) {
            if (response.showModal) {
                $('#campaignNamePreview').text(formatText(response.campaigndata?.campaignName));
                $('#agentIdPreview').text(formatText(response.campaigndata?.agentID));
                $('#template').text(formatText(response.campaigndata?.templateName));
                $('#messageType').text(formatText(response.campaigndata?.rcsMessageTypeName));
                $('#fileName').text(formatText(response.campaigndata?.originalFileName));
                $('#duplicateNumber').text(response.campaigndata?.duplicateNumberCount || 0);
                //$('#blackListNumber').text(response.campaigndata?.blacklistedCount || 0);
                $('#totalNum').text(response.campaigndata?.totalNumberCount || 0);
                var modal = new bootstrap.Modal(document.getElementById('mdlSendnow'));
                modal.show();
            } else {
                showNotification('danger', response.message || 'Validation failed.');
            }
        },
        error: function () {
            showNotification('danger', 'An error occurred while processing the request.');
        }
    });
}

function submitSendForm(button) {
    button.disabled = true;
    button.innerHTML = '⏳ Sending...';
    UiBlocker.block("🚀 Sending the campaign... Please wait.");
    // AJAX Call
    $.ajax({
        url: '/RCSMessage/RCSSendMessage/SaveRcsMessage',
        method: 'POST',
        data: "",
        contentType: false,
        processData: false,
        success: function (response) {
            UiBlocker.unblock();
            button.disabled = false;
            button.innerHTML = 'Confirm & Send';
            if (response.success) {
                showNotification('success', response.message);
                $('#mdlSendnow').modal('hide');
                window.location.href = response.redirectUrl; // 🚀 Redirect
            }
            else {
                showNotification('danger', response.message);
            }
        },
        error: function () {
            UiBlocker.unblock();
            button.disabled = false;
            button.innerHTML = 'Confirm & Send';
            showNotification('danger', 'An error occurred while processing the request.');
        },
        omplete: function () {
            UiBlocker.unblock();
            button.disabled = false;
            button.innerHTML = 'Confirm & Send';
        }
    });
}
function formatText(text) {
    return text ? text.trim() : 'N/A';
}
