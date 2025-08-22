document.addEventListener("DOMContentLoaded", function () {
    const templateTypeSelect = document.getElementById("TemplateType");
    const cardOrientationSelect = document.getElementById("CardOrientation");
    const mediaSizeSelect = document.getElementById("MediaSize");
    const cardAlignmentSelect = document.getElementById("CardAlignment");
    const textArea = document.getElementById("textcard");
    const descriptionArea = document.getElementById("CardDescription");
    const textMessageArea = document.getElementById("TextMessage");

    const mobileContainer = document.querySelector(".mobilecard");

    const verticalContainer = document.querySelector(".vertical");
    const horizontalContainer = document.querySelector(".horizontal");
    const richCardContainer = document.querySelector(".richcards");

    const verticalPreview = document.getElementById("preview-card");
    const horizontalPreview = document.getElementById("horizontal-card");

    const verticalTextContainer = verticalContainer.querySelector(".text-container");
    const horizontalTextContainer = horizontalContainer.querySelector(".text-container");

    // Get button containers
    const verticalBtnContainer = document.querySelector(".vertical .btn-container");
    const horizontalBtnContainer = document.querySelector(".horizontal .btn-container");

    // Shared elements
    const titleElement = document.createElement("p");
    const descriptionElement = document.createElement("p");
    const textMessageElement = document.createElement("p");

    titleElement.style.fontWeight = "bold";
    titleElement.style.wordBreak = "break-word";
    titleElement.style.overflowWrap = "break-word";
    titleElement.style.whiteSpace = "normal";

    descriptionElement.style.fontSize = "12px";
    descriptionElement.style.wordBreak = "break-word";
    descriptionElement.style.overflowWrap = "break-word";
    descriptionElement.style.whiteSpace = "normal";

    textMessageElement.style.fontSize = "14px";
    textMessageElement.style.wordBreak = "break-word";
    textMessageElement.style.overflowWrap = "break-word";
    textMessageElement.style.whiteSpace = "normal";

    function extractTextContent(fullText) {
        const variablesIndex = fullText.indexOf("Variables");
        if (variablesIndex !== -1) {
            return fullText.substring(0, variablesIndex).trim();
        }
        return fullText.trim();
    }
    function updateMobilePreview() {
        const templateType = templateTypeSelect.value;
        const cardOrientation = cardOrientationSelect.value;
        const mediaSize = mediaSizeSelect.value;
        const cardAlignment = cardAlignmentSelect.value;
        let textContent = extractTextContent(textArea.value);
        let descriptionContent = extractTextContent(descriptionArea.value);
        let textMessageContent = textMessageArea ? extractTextContent(textMessageArea.value) : "";
        const mobileWidth = mobileContainer.clientWidth;

        if (templateType === "1" || templateType === "3") {
            verticalContainer.style.display = "none";
            horizontalContainer.style.display = "none";
            if (richCardContainer) richCardContainer.style.display = "none";
        } else {
            verticalContainer.style.display = "none";
            horizontalContainer.style.display = "none";
            if (richCardContainer) richCardContainer.style.display = "block";
        }

        titleElement.innerHTML = textContent.replace(/\n/g, "<br>");
        descriptionElement.innerHTML = descriptionContent.replace(/\n/g, "<br>");
        textMessageElement.innerHTML = textMessageContent.replace(/\n/g, "<br>");

        verticalTextContainer.innerHTML = "";
        horizontalTextContainer.innerHTML = "";

        if (templateType === "3") {
            verticalTextContainer.appendChild(textMessageElement);
        }

        if (templateType === "1") {
            if (cardOrientation === "1") {
                verticalTextContainer.appendChild(titleElement);
                verticalTextContainer.appendChild(descriptionElement);
            } else {
                horizontalTextContainer.appendChild(titleElement);
                horizontalTextContainer.appendChild(descriptionElement);
            }
        }

        let aspectRatio, defaultHeight;

        if (templateType === "3") {
            verticalContainer.style.display = "block";
            horizontalContainer.style.display = "none";
            verticalPreview.style.display = "none";

            verticalTextContainer.style.textAlign = "left";
        }

        if (templateType === "1") {
            // Set aspect ratio based on mediaSize and cardOrientation
            if (cardOrientation === "1") {
                // Tall (3) = 1:1 ratio, Short (2) = 3:1, Medium (1 or default) = 2:1
                aspectRatio = mediaSize === "2" ? 3 / 1 : mediaSize === "3" ? 1 / 1 : 2 / 1;
            } else {
                aspectRatio = 3 / 4;
            }
        }

        if (templateType === "1") {
            if (cardOrientation === "1") {
                verticalContainer.style.display = "block";
                horizontalContainer.style.display = "none";

                if (aspectRatio) {
                    // Calculate height = width / aspectRatio
                    defaultHeight = mobileWidth / aspectRatio;
                    verticalPreview.style.height = `${defaultHeight}px`;
                    verticalPreview.style.display = "block";
                } else {
                    verticalPreview.style.display = "none";
                }

                titleElement.style.fontSize = mediaSize === "2" ? "14px" : "16px";
                verticalTextContainer.style.textAlign = "left";
            } else {
                verticalContainer.style.display = "none";
                horizontalContainer.style.display = "flex";
                horizontalContainer.style.flexDirection = cardAlignment === "1" ? "row" : "row-reverse";
                horizontalTextContainer.style.textAlign = "left";
                horizontalTextContainer.style.flex = "1";

                // Calculate image width (50% of container)
                const imageWidth = mobileWidth * 0.5;
                const calculatedImageHeight = imageWidth * (4 / 3);

                // Force a reflow to ensure all content is rendered
                horizontalContainer.offsetHeight;

                // Get total height including text and buttons
                const textContentHeight = horizontalTextContainer.offsetHeight;
                const btnContainerHeight = horizontalBtnContainer.offsetHeight || 0;

                // Add 5px buffer to account for any potential gap
                const totalContentHeight = textContentHeight + btnContainerHeight + 5;

                // Use the max of content height or calculated image height
                const finalHeight = Math.max(totalContentHeight, calculatedImageHeight);

                // Apply height to image and container to ensure no gap
                horizontalPreview.style.height = `${finalHeight}px`;
                horizontalContainer.style.height = `${finalHeight}px`; // Set fixed height instead of min-height
                horizontalContainer.style.overflow = "hidden"; // Prevent any overflow

                titleElement.style.fontSize = "18px";
            }
        }
    }

    //function updateMobilePreview() {
    //    const templateType = templateTypeSelect.value;
    //    const cardOrientation = cardOrientationSelect.value;
    //    const mediaSize = mediaSizeSelect.value;
    //    const cardAlignment = cardAlignmentSelect.value;
    //    let textContent = extractTextContent(textArea.value);
    //    let descriptionContent = extractTextContent(descriptionArea.value);
    //    let textMessageContent = textMessageArea ? extractTextContent(textMessageArea.value) : "";
    //    const mobileWidth = mobileContainer.clientWidth;

    //    if (templateType === "1" || templateType === "3") {
    //        verticalContainer.style.display = "none";
    //        horizontalContainer.style.display = "none";
    //        if (richCardContainer) richCardContainer.style.display = "none";
    //    } else {
    //        verticalContainer.style.display = "none";
    //        horizontalContainer.style.display = "none";
    //        if (richCardContainer) richCardContainer.style.display = "block";
    //    }

    //    titleElement.innerHTML = textContent.replace(/\n/g, "<br>");
    //    descriptionElement.innerHTML = descriptionContent.replace(/\n/g, "<br>");
    //    textMessageElement.innerHTML = textMessageContent.replace(/\n/g, "<br>");

    //    verticalTextContainer.innerHTML = "";
    //    horizontalTextContainer.innerHTML = "";

    //    if (templateType === "3") {
    //        verticalTextContainer.appendChild(textMessageElement);
    //    }

    //    if (templateType === "1") {
    //        if (cardOrientation === "1") {
    //            verticalTextContainer.appendChild(titleElement);
    //            verticalTextContainer.appendChild(descriptionElement);
    //        } else {
    //            horizontalTextContainer.appendChild(titleElement);
    //            horizontalTextContainer.appendChild(descriptionElement);
    //        }
    //    }

    //    let aspectRatio, defaultHeight;

    //    if (templateType === "3") {
    //        verticalContainer.style.display = "block";
    //        horizontalContainer.style.display = "none";
    //        verticalPreview.style.display = "none";

    //        verticalTextContainer.style.textAlign = "left";
    //    }

    //    if (templateType === "1") {
    //        aspectRatio = cardOrientation === "1"
    //            ? (mediaSize === "2" ? 3 / 1 : 2 / 1)
    //            : 3 / 4;
    //    }

    //    if (templateType === "1") {
    //        if (cardOrientation === "1") {
    //            verticalContainer.style.display = "block";
    //            horizontalContainer.style.display = "none";

    //            if (aspectRatio) {
    //                defaultHeight = mobileWidth / aspectRatio;
    //                verticalPreview.style.height = `${defaultHeight}px`;
    //                verticalPreview.style.display = "block";
    //            } else {
    //                verticalPreview.style.display = "none";
    //            }

    //            titleElement.style.fontSize = mediaSize === "2" ? "14px" : "16px";
    //            verticalTextContainer.style.textAlign = "left";
    //        } else {
    //            verticalContainer.style.display = "none";
    //            horizontalContainer.style.display = "flex";
    //            horizontalContainer.style.flexDirection = cardAlignment === "1" ? "row" : "row-reverse";
    //            horizontalTextContainer.style.textAlign = "left";
    //            horizontalTextContainer.style.flex = "1";

    //            // Calculate image width (50% of container)
    //            const imageWidth = mobileWidth * 0.5;
    //            const calculatedImageHeight = imageWidth * (4 / 3);

    //            // Force a reflow to ensure all content is rendered
    //            horizontalContainer.offsetHeight;

    //            // Get total height including text and buttons
    //            const textContentHeight = horizontalTextContainer.offsetHeight;
    //            const btnContainerHeight = horizontalBtnContainer.offsetHeight || 0;

    //            // Add 5px buffer to account for any potential gap
    //            const totalContentHeight = textContentHeight + btnContainerHeight + 5;

    //            // Use the max of content height or calculated image height
    //            const finalHeight = Math.max(totalContentHeight, calculatedImageHeight);

    //            // Apply height to image and container to ensure no gap
    //            horizontalPreview.style.height = `${finalHeight}px`;
    //            horizontalContainer.style.height = `${finalHeight}px`; // Set fixed height instead of min-height
    //            horizontalContainer.style.overflow = "hidden"; // Prevent any overflow

    //            titleElement.style.fontSize = "18px";
    //        }
    //    }
    //}

    // Add event listeners for form elements
    [templateTypeSelect, cardOrientationSelect, mediaSizeSelect, cardAlignmentSelect].forEach(select => {
        select.addEventListener("change", updateMobilePreview);
    });

    [textArea, descriptionArea, textMessageArea].forEach(input => {
        if (input) {
            input.addEventListener("input", updateMobilePreview);
        }
    });

    // Call updateMobilePreview when suggestion buttons are updated
    // Add an observer for button container changes
    const btnContainerObserver = new MutationObserver(updateMobilePreview);
    btnContainerObserver.observe(verticalBtnContainer, { childList: true, subtree: true });
    btnContainerObserver.observe(horizontalBtnContainer, { childList: true, subtree: true });

    // Variable insert buttons
    const addVariableButton = document.getElementById("addVariable");
    if (addVariableButton) {
        addVariableButton.addEventListener("click", () => setTimeout(updateMobilePreview, 50));
    }

    const addDescVariableButton = document.getElementById("addVar");
    if (addDescVariableButton) {
        addDescVariableButton.addEventListener("click", () => setTimeout(updateMobilePreview, 50));
    }


    // Initial preview update
    updateMobilePreview();
});

//vertical and horizontal
document.addEventListener("DOMContentLoaded", function () {
    // Get the btn-container divs
    const verticalBtnContainer = document.querySelector(".vertical .btn-container");
    const horizontalBtnContainer = document.querySelector(".horizontal .btn-container");

    // Style the vertical btn-container
    verticalBtnContainer.style.display = "flex";
    verticalBtnContainer.style.flexDirection = "column";
    verticalBtnContainer.style.alignItems = "center";
    verticalBtnContainer.style.gap = "10px";
    verticalBtnContainer.style.padding = "10px 0";

    // Style the horizontal btn-container to be vertical
    horizontalBtnContainer.style.display = "flex";
    horizontalBtnContainer.style.flexDirection = "column"; // Change to column
    horizontalBtnContainer.style.alignItems = "center";
    horizontalBtnContainer.style.gap = "10px";
    horizontalBtnContainer.style.padding = "10px 0"; // Match vertical padding

    // Function to update the suggestion buttons preview
    function updateSuggestionButtonsPreview() {
        // Clear previous suggestion buttons
        verticalBtnContainer.innerHTML = "";
        horizontalBtnContainer.innerHTML = "";

        // Find all visible suggestion forms
        const suggestionForms = document.querySelectorAll(".suggestion-form");

        let verticalButtons = [];
        let horizontalButtons = [];

        suggestionForms.forEach(form => {
            const formId = form.getAttribute("data-id");
            const actionSelect = form.querySelector(".actionSelect");

            if (actionSelect && actionSelect.value) {
                const actionType = actionSelect.value;
                let displayText = "";
                let urlValue = "";

                // Get the text based on action type
                if (actionType === "Reply") { // Reply
                    const replyTextInput = form.querySelector(`#replyText-${formId}`);
                    displayText = replyTextInput ? replyTextInput.value.trim() : "";
                } else if (actionType === "OpenUrl") { // URL Action
                    const urlTextInput = form.querySelector(`#urlText-${formId}`);
                    const urlInput = form.querySelector(`#urlInput-${formId}`);

                    displayText = urlTextInput ? urlTextInput.value.trim() : "";
                    urlValue = urlInput ? urlInput.value.trim() : "";
                } else if (actionType === "Dial") { // Dialer Action
                    const dialerTextInput = form.querySelector(`#dialerText-${formId}`);
                    displayText = dialerTextInput ? dialerTextInput.value.trim() : "";
                }

                // Create a text element only if there's text to display
                if (displayText || urlValue) {
                    const suggestionSpan = document.createElement("span");
                    suggestionSpan.style.color = "#1976D2"; // Blue color
                    suggestionSpan.style.display = "flex";
                    suggestionSpan.style.alignItems = "center";
                    suggestionSpan.style.fontSize = "14px";

                    // Add icon based on action type
                    let icon = document.createElement("i");
                    icon.style.marginRight = "5px";

                    if (actionType === "Reply") { // Reply
                        icon.className = "fa fa-comment";
                    } else if (actionType === "OpenUrl") { // URL
                        icon.className = "fa fa-globe"; // Browser icon
                    } else if (actionType === "Dial") { // Phone
                        icon.className = "fa fa-phone";
                    }

                    suggestionSpan.appendChild(icon);

                    // Special case for URL - make it clickable
                    if (actionType === "OpenUrl") {
                        const urlAnchor = document.createElement("a");
                        urlAnchor.href = urlValue.startsWith("http") ? urlValue : `https://${urlValue}`; // Ensure valid URL
                        urlAnchor.target = "_blank"; // Open in new tab
                        urlAnchor.style.color = "#1976D2";
                        urlAnchor.style.textDecoration = "none";
                        urlAnchor.textContent = displayText || urlValue; // Show displayText if available, else URL

                        suggestionSpan.appendChild(urlAnchor);
                    } else {
                        // For Reply & Phone, just add text
                        suggestionSpan.appendChild(document.createTextNode(displayText));
                    }

                    // Add to both vertical and horizontal button arrays
                    verticalButtons.push(suggestionSpan.cloneNode(true)); // Create a clone for each container
                    horizontalButtons.push(suggestionSpan.cloneNode(true)); // Clone for horizontal as well
                }
            }
        });

        // Display vertical buttons with hr separation
        verticalButtons.forEach((button, index) => {
            verticalBtnContainer.appendChild(button);

            // Add hr after each button except the last one
            if (index < verticalButtons.length - 1) {
                const hr = document.createElement("hr");
                hr.style.width = "85%"; // Adjust the width as needed
                hr.style.margin = "10px auto"; // Center the hr
                verticalBtnContainer.appendChild(hr);
            }
        });

        // Display horizontal buttons with hr separation
        horizontalButtons.forEach((button, index) => {
            horizontalBtnContainer.appendChild(button);

            // Add hr after each button except the last one
            if (index < horizontalButtons.length - 1) {
                const hr = document.createElement("hr");
                hr.style.width = "85%"; // Adjust the width as needed
                hr.style.margin = "10px auto"; // Center the hr
                horizontalBtnContainer.appendChild(hr);
            }
        });
    }

    // Add event listeners to update the suggestion buttons preview
    document.addEventListener("input", function (event) {
        if (event.target.id && (
            event.target.id.startsWith("replyText-") ||
            event.target.id.startsWith("urlText-") ||
            event.target.id.startsWith("urlInput-") ||
            event.target.id.startsWith("dialerText-")
        )) {
            updateSuggestionButtonsPreview();
        }
    });

    // Listen for changes in action selection
    document.addEventListener("change", function (event) {
        if (event.target.classList.contains("actionSelect")) {
            updateSuggestionButtonsPreview();
        }
    });

    // Listen for suggestion form additions and removals
    const suggestionContainer = document.getElementById("suggestionContainer");
    const observer = new MutationObserver(updateSuggestionButtonsPreview);
    observer.observe(suggestionContainer, { childList: true });

    // Listen for suggestion deletion
    suggestionContainer.addEventListener("click", function (event) {
        if (event.target.closest(".deleteSuggestion")) {
            setTimeout(updateSuggestionButtonsPreview, 10);
        }
    });

    // Listen for cancel button
    const cancelSuggestionBtn = document.getElementById("cancelSuggestion");
    if (cancelSuggestionBtn) {
        cancelSuggestionBtn.addEventListener("click", function () {
            setTimeout(updateSuggestionButtonsPreview, 10);
        });
    }

    // Initial update
    updateSuggestionButtonsPreview();
});

document.addEventListener("DOMContentLoaded", function () {
    const mediaInput = document.getElementById("MediaUploadInput");
    const previewCard = document.getElementById("preview-card");

    mediaInput.addEventListener("change", function (event) {
        const file = event.target.files[0];
        previewCard.innerHTML = ""; // Clear previous preview content (both image and video)

        // Make preview card visible
        previewCard.style.display = "block";

        if (file && file.type.startsWith("video/")) {
            const url = URL.createObjectURL(file);
            const video = document.createElement("video");
            video.src = url;
            video.controls = true;  // Show controls for user to play the video
            video.autoplay = false;  // Explicitly disable autoplay
            video.style.width = "100%";  // Ensure video fills the preview container
            video.style.height = "100%"; // Adjust to container's height
            previewCard.appendChild(video);
        }
    });
});

// cards mobile privew
function updateRichCardPreview() {
    const preCard = document.getElementById("pre-card");
    const mediaSizeSelect = document.getElementById("MediaSize");

    if (!preCard || !mediaSizeSelect) return;

    const mediaSize = mediaSizeSelect.value;
    const scrollPosition = preCard.scrollTop;
    preCard.innerHTML = "";

    if (cardHistory.length > 0) {
        let cardsHtml = '';

        cardHistory.forEach(cardId => {
            if (!cardId.startsWith("card")) return;

            const cardNum = cardId.replace('card', '').trim();
            if (isNaN(cardNum) || cardNum === "") return;

            const cardTitle = (document.getElementById(`textcard${cardNum}`)?.value || '').replace(/\n/g, "<br>");
            const cardDesc = (document.getElementById(`CardDescription${cardNum}`)?.value || '').replace(/\n/g, "<br>");

            // Media
            const mediaInfo = cardImages.find(imgInfo => imgInfo.cardId === cardId);
            let mediaSrc = '', mediaType = 'image';
            if (mediaInfo) {
                if (mediaInfo.type === 'image') {
                    mediaSrc = mediaInfo.url;
                } else if (mediaInfo.type === 'video' && mediaInfo.thumbnail?.url) {
                    mediaSrc = mediaInfo.thumbnail.url;
                    mediaType = 'video';
                }
            }

            let cardWidth = '280px', cardHeight = '204px';
            if (mediaSize === '2') {
                cardWidth = '210px';
                cardHeight = '150px';
            }

            // Suggestion buttons
            let buttonsHtml = '';
            const suggCardContainer = document.getElementById(`suggCardContainer${cardNum}`);
            if (suggCardContainer) {
                const suggestions = suggCardContainer.querySelectorAll('.suggestion-form');
                let buttonCounter = 0;

                suggestions.forEach(suggestion => {
                    const actionSelect = suggestion.querySelector('.actionSelect');
                    const actionType = actionSelect?.value || '';
                    const uniqueId = suggestion.dataset.id;
                    let buttonText = '', additionalData = '', iconClass = '';

                    switch (actionType) {
                        case 'Reply':
                            buttonText = suggestion.querySelector(`#replyText-${cardNum}-${uniqueId}`)?.value || '';
                            iconClass = "fa fa-comment";
                            break;
                        case 'OpenUrl':
                            buttonText = suggestion.querySelector(`#urlText-${cardNum}-${uniqueId}`)?.value || '';
                            additionalData = suggestion.querySelector(`#urlInput-${cardNum}-${uniqueId}`)?.value || '';
                            iconClass = "fa fa-globe";
                            break;
                        case 'Dial':
                            buttonText = suggestion.querySelector(`#dialerText-${cardNum}-${uniqueId}`)?.value || '';
                            iconClass = "fa fa-phone";
                            break;
                        default:
                            break;
                    }

                    //if (buttonText) {
                    //    if (actionType === "OpenUrl" && additionalData) {
                    //        const url = additionalData.startsWith("http") ? additionalData : `https://${additionalData}`;
                    //        buttonsHtml += `
                    //            <a href="${url}" target="_blank"
                    //               style="display: inline-flex; align-items: center; padding: 5px 10px; margin: 5px;
                    //                      border: none; border-radius: 5px; text-decoration: none; color: #1976D2;">
                    //                <i class="${iconClass}" style="margin-right: 5px;"></i>${buttonText}
                    //            </a>`;
                    //    } else {
                    //        buttonsHtml += `
                    //            <button style="display: inline-flex; align-items: center; padding: 5px 10px; margin: 5px;
                    //                           background-color: #e0e0e000; border: none; border-radius: 5px; color: #1976D2;">
                    //                <i class="${iconClass}" style="margin-right: 5px;"></i>${buttonText}
                    //            </button>`;
                    //    }

                    //    buttonCounter++;
                    //    if (buttonCounter === 1 && suggestions.length > 1) {
                    //        buttonsHtml += `<hr style="width: 85%; margin: 10px auto;">`;
                    //    }
                    //}
                    if (buttonText) {
                        const buttonContent = `
        <div style="display: flex; gap: 7px; align-items: center; justify-content: center; padding: 10px 0;">
            <i class="${iconClass}" style="font-size: 14px; color: #1976D2; margin-bottom: 5px;"></i>
            <span style="font-size: 14px; color: #1976D2;">${buttonText}</span>
        </div>`;

                        if (actionType === "OpenUrl" && additionalData) {
                            const url = additionalData.startsWith("http") ? additionalData : `https://${additionalData}`;
                            buttonsHtml += `<a href="${url}" target="_blank" style="text-decoration: none;">${buttonContent}</a>`;
                        } else {
                            buttonsHtml += `<div>${buttonContent}</div>`;
                        }

                        // Add divider if not last button
                        if (buttonCounter < suggestions.length - 1) {
                            buttonsHtml += `<hr style="width: 90%; margin: 0 auto; border: none; border-top: 1px solid #e0e0e0;">`;
                        }

                        buttonCounter++;
                    }

                });
            }

            // Append card HTML
            const media = getCardMedia(cardId);
            function getCardMedia(cardId) {
                let mediaSrc = '';
                let mediaType = 'image';

                // 1. Try from cardImages (if uploaded/edited live)
                const mediaInfo = cardImages.find(m => m.cardId === cardId);
                if (mediaInfo) {
                    if (mediaInfo.type === 'video' && mediaInfo.thumbnail?.url) {
                        return { type: 'video', url: mediaInfo.thumbnail.url, videoUrl: mediaInfo.video?.url, fileType: mediaInfo.video?.file?.type };
                    } else if (mediaInfo.type === 'image') {
                        return { type: 'image', url: mediaInfo.url };
                    }
                }

                // 2. Fallback: Try from templateModel.component.cards
                if (window.templateModel && window.templateModel.component) {
                    const componentData = typeof window.templateModel.component === 'string'
                        ? JSON.parse(window.templateModel.component)
                        : window.templateModel.component;

                    const cards = componentData.cards || [];
                    const card = cards.find(c => c.cardId === cardId.replace('card', ''));
                    if (card && card.cardMedia && card.cardMedia.mediaUrl) {
                        return { type: card.cardMedia.mediaType || 'image', url: card.cardMedia.mediaUrl };
                    }
                }

                return null;
            }


            cardsHtml += `
            <div class="card-preview" data-card-id="${cardId}" style="width: ${cardWidth};">
                <div class="image-container" style="width: 100%; aspect-ratio: ${parseInt(cardWidth) / parseInt(cardHeight)};
                                                      overflow: hidden; background-color: #f0f0f0; display: flex; 
                                                      justify-content: center; align-items: center;">
                    ${media
                            ? media.type === 'image'
                                ? `<img src="${media.url}" style="display: block; width: 100%; height: 100%; object-fit: cover;">`
                                : `<video controls style="display: block; width: 100%; height: 100%; object-fit: cover;">
                                        <source src="${media.videoUrl || media.url}" type="${media.fileType || 'video/mp4'}">
                                        Your browser does not support the video tag.
                                   </video>`
                            : '<div style="font-size: 12px; color: #777;">No Media</div>'
                        }
                </div>
                <div class="text-container" style="overflow: hidden;">
                    <p style="font-weight: bold; font-size: 18px; overflow-wrap: anywhere; word-break: break-word;">
                        ${cardTitle}
                    </p>
                    <p style="font-size: 12px; overflow-wrap: anywhere; word-break: break-word;">
                        ${cardDesc}
                    </p>
                </div>
               <div class="btn-container" style="display: flex; flex-direction: column; align-items: center; gap: 0px; padding: 10px 0;">
                    ${buttonsHtml}
                </div>

            </div>`;
           
        });

        preCard.innerHTML = `<div class="card-preview-container">${cardsHtml}</div>`;
        preCard.scrollTop = scrollPosition;

        // Rebind live listeners for title/desc/suggestions
        cardHistory.forEach(cardId => {
            const cardNum = cardId.replace('card', '').trim();
            if (isNaN(cardNum) || cardNum === "") return;

            const titleInput = document.getElementById(`textcard${cardNum}`);
            const descInput = document.getElementById(`CardDescription${cardNum}`);
            const suggCardContainer = document.getElementById(`suggCardContainer${cardNum}`);

            if (titleInput) titleInput.addEventListener('input', updateRichCardPreview);
            if (descInput) descInput.addEventListener('input', updateRichCardPreview);

            if (suggCardContainer) {
                suggCardContainer.querySelectorAll('input, select, textarea').forEach(input => {
                    input.addEventListener('input', updateRichCardPreview);
                    input.addEventListener('change', updateRichCardPreview);
                    input.addEventListener('keyup', updateRichCardPreview);
                });
            }
        });
    } else {
        preCard.innerHTML = "No cards added yet.";
    }
}

//function updateRichCardPreview() {
//    const preCard = document.getElementById("pre-card");
//    const mediaSizeSelect = document.getElementById("MediaSize");

//    if (!preCard || !mediaSizeSelect) return;

//    const mediaSize = mediaSizeSelect.value;
//    const scrollPosition = preCard.scrollTop;

//    preCard.innerHTML = "";

//    if (cardHistory.length > 0) {
//        let cardsHtml = '';

//        cardHistory.forEach(cardId => {
//            if (!cardId.startsWith("card")) return;

//            const cardNum = cardId.replace('card', '').trim();
//            if (isNaN(cardNum) || cardNum === "") return;

//            //const cardTitle = document.getElementById(`textcard${cardNum}`)?.value || '';
//            //const cardDesc = document.getElementById(`CardDescription${cardNum}`)?.value || '';
//            const cardTitle = (document.getElementById(`textcard${cardNum}`)?.value || '').replace(/\n/g, "<br>");
//            const cardDesc = (document.getElementById(`CardDescription${cardNum}`)?.value || '').replace(/\n/g, "<br>");


//            // Retrieve the stored image or video URL
//            const mediaInfo = cardImages.find(imgInfo => imgInfo.cardId === cardId);
//            let mediaSrc = '';
//            let mediaType = 'image'; // Default to image

//            if (mediaInfo) {
//                if (mediaInfo.type === 'image') {
//                    mediaSrc = mediaInfo.url;
//                } else if (mediaInfo.type === 'video' && mediaInfo.thumbnail && mediaInfo.thumbnail.url) {
//                    mediaSrc = mediaInfo.thumbnail.url; // Show video thumbnail
//                    mediaType = 'video';
//                }
//            }

//            let cardPaddingBottom = '80%';
//            let cardWidth = '280px';
//            let cardHeight = '204px';

//            if (mediaSize === '1') {
//                cardWidth = '280px';
//                cardHeight = '204px';
//                cardPaddingBottom = '80%';
//            } else if (mediaSize === '2') {
//                cardWidth = '210px';
//                cardHeight = '150px';
//                cardPaddingBottom = '75%';
//            }

//            let buttonsHtml = '';
//            const suggCardContainer = document.getElementById(`suggCardContainer${cardNum}`);

//            if (suggCardContainer) {
//                const suggestions = suggCardContainer.querySelectorAll('.suggestion-form');
//                let buttonCounter = 0;

//                suggestions.forEach(suggestion => {
//                    const actionSelect = suggestion.querySelector('.actionSelect');
//                    const actionType = actionSelect ? actionSelect.value : '';
//                    let buttonText = '';
//                    let additionalData = '';
//                    let iconClass = '';

//                    switch (actionType) {
//                        case 'Reply':
//                            buttonText = suggestion.querySelector(`#replyText-${suggestion.dataset.id}`)?.value || '';
//                            iconClass = "fa fa-comment";
//                            break;
//                        case 'OpenUrl':
//                            buttonText = suggestion.querySelector(`#urlText-${suggestion.dataset.id}`)?.value || '';
//                            additionalData = suggestion.querySelector(`#urlInput-${suggestion.dataset.id}`)?.value || '';
//                            iconClass = "fa fa-globe";
//                            break;
//                        case 'Dial':
//                            buttonText = suggestion.querySelector(`#dialerText-${suggestion.dataset.id}`)?.value || '';
//                            iconClass = "fa fa-phone";
//                            break;
//                        default:
//                            break;
//                    }

//                    if (buttonText) {
//                        if (actionType === "OpenUrl" && additionalData) {
//                            buttonsHtml += `<a href="${additionalData.startsWith("http") ? additionalData : `https://${additionalData}`}" target="_blank" style="display: inline-flex; align-items: center; padding: 5px 10px; margin: 5px; border: none; border-radius: 5px; text-decoration: none; color: #1976D2;">
//                                                <i class="${iconClass}" style="margin-right: 5px;"></i> ${buttonText}
//                                            </a>`;
//                        } else {
//                            buttonsHtml += `<button style="display: inline-flex; align-items: center; padding: 5px 10px; margin: 5px; background-color: #e0e0e000; border: none; border-radius: 5px; color: #1976D2;">
//                                                <i class="${iconClass}" style="margin-right: 5px;"></i> ${buttonText}
//                                            </button>`;
//                        }
//                        buttonCounter++;
//                        if (buttonCounter === 1 && suggestions.length > 1) {
//                            buttonsHtml += `<hr style="width: 85%; margin: 10px auto;">`;
//                        }
//                    }
//                });
//            }

//            cardsHtml += `
//                <div class="card-preview" data-card-id="${cardId}" style="width: ${cardWidth};">
//                    <div class="image-container" style="width: 100%; aspect-ratio: ${parseInt(cardWidth) / parseInt(cardHeight)}; overflow: hidden; background-color: #f0f0f0; display: flex; justify-content: center; align-items: center;">
//                        ${mediaSrc ? (mediaType === 'image' ? `<img src="${mediaSrc}" style="display: block; width: 100%; height: 100%; object-fit: cover;">` :
//                    `<video controls style="display: block; width: 100%; height: 100%; object-fit: cover;">
//                                                        <source src="${mediaInfo.video.url}" type="${mediaInfo.video.file.type}">
//                                                        Your browser does not support the video tag.
//                                                    </video>`) : '<div style="font-size: 12px; color: #777;">No Image</div>'}
//                    </div>
//                    <div class="text-container" style="overflow: hidden;">
//                        <p style="font-weight: bold; font-size: 18px; overflow-wrap: anywhere; word-break: break-word; white-space: normal;">
//                            ${cardTitle}
//                        </p>
//                        <p style="font-size: 12px; white-space: normal; overflow-wrap: anywhere; word-break: break-word;">
//                            ${cardDesc}
//                        </p>
//                    </div>
//                    <div class="btn-container" style="display: flex; flex-direction: column; align-items: center; padding: 10px 0;">
//                        ${buttonsHtml}
//                    </div>
//                </div>
//            `;
//        });

//        preCard.innerHTML = `
//            <div class="card-preview-container">
//                ${cardsHtml}
//            </div>
//        `;
//        preCard.scrollTop = scrollPosition;

//        cardHistory.forEach(cardId => {
//            const cardNum = cardId.replace('card', '').trim();
//            if (isNaN(cardNum) || cardNum === "") return;

//            const titleInput = document.getElementById(`textcard${cardNum}`);
//            const descInput = document.getElementById(`CardDescription${cardNum}`);
//            const suggCardContainer = document.getElementById(`suggCardContainer${cardNum}`);

//            if (titleInput) titleInput.addEventListener('input', updateRichCardPreview);
//            if (descInput) descInput.addEventListener('input', updateRichCardPreview);

//            if (suggCardContainer) {
//                const suggestionInputs = suggCardContainer.querySelectorAll('input, select, textarea');
//                suggestionInputs.forEach(input => {
//                    input.addEventListener('input', updateRichCardPreview);
//                    input.addEventListener('change', updateRichCardPreview);
//                    input.addEventListener('keyup', updateRichCardPreview);
//                });
//            }
//        });
//    } else {
//        preCard.innerHTML = "No cards added yet.";
//    }
//}

document.getElementById("MediaSize").addEventListener("change", updateRichCardPreview);



document.addEventListener("DOMContentLoaded", initializeMediaInput);

function initializeMediaInput() {
    const verticalPreviewCard = document.getElementById("preview-card");
    const horizontalPreviewCard = document.getElementById("horizontal-card");
    const mediaUploadInput = document.getElementById("MediaUploadInput");

    let imgPath = "";

    // Check if cards array exists and has at least one card
    if (window.templateModel
        && Array.isArray(window.templateModel.cards)
        && window.templateModel.cards.length > 0) {

        const firstCard = window.templateModel.cards[0];

        if (firstCard.cardMedia && firstCard.cardMedia.mediaUrl) {
            imgPath = firstCard.cardMedia.mediaUrl;
        }
    }

    if (imgPath) {
        const createImage = (src) => {
            const img = document.createElement("img");
            img.src = src;
            img.style.maxWidth = "100%";
            img.style.width = "100%";
            img.style.height = "100%";
            img.style.objectFit = "cover";
            return img;
        };

        // Update vertical preview
        if (verticalPreviewCard) {
            verticalPreviewCard.innerHTML = "";
            verticalPreviewCard.appendChild(createImage(imgPath));
        }

        // Update horizontal preview
        if (horizontalPreviewCard) {
            horizontalPreviewCard.innerHTML = "";
            horizontalPreviewCard.appendChild(createImage(imgPath));
        }

        //// Disable media input
        //if (mediaUploadInput) {
        //    mediaUploadInput.disabled = true;
        //}
    } else {
        // Clear previews and enable input if no image
        if (verticalPreviewCard) verticalPreviewCard.innerHTML = "";
        if (horizontalPreviewCard) horizontalPreviewCard.innerHTML = "";
        if (mediaUploadInput) mediaUploadInput.disabled = false;
    }
}


function getFileName(filePath) {
    if (filePath) {
        return filePath.substring(filePath.lastIndexOf('/') + 1);
    }
    return "";
}

const componentJson = document.getElementById('componentJson').value;
loadPreviewFromComponent(componentJson);

function loadPreviewFromComponent(componentJson) {
    try {
        const data = JSON.parse(componentJson);

        if (parseInt(data.templateType) === 1) {
            const previewCard = document.getElementById('preview-card');
            if (previewCard && data.cardMedia && data.cardMedia.mediaUrl) {
                previewCard.style.backgroundImage = `url('${data.cardMedia.mediaUrl}')`;
                console.log("Background image set to:", data.cardMedia.mediaUrl);
            } else {
                console.warn("No valid cardMedia fileUrl found in component data.");
            }
        } else {
            console.log("Template type is not 1. Skipping preview card update.");
        }
    } catch (err) {
        console.error("Error parsing JSON:", err);
    }
}