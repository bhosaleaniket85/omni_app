document.addEventListener("DOMContentLoaded", () => templateManager.init());

const templateManager = {
    cache: {},

    init() {;
        this.cacheDOM();
        this.bindEvents();
        this.setComponentValues();
        this.enforceDetailsRules();
        this.updateAllCharCounts();
        this.validateFormFields();
        this.updateBodyPreview();
    },

    cacheDOM() {
        const ids = ["TemplateName", "templateNameChar", "TemplateNameError", "templateWarningIcon", "variableTypeDropdown", "mediaSampleDropdown",
            "mediaUploadContainer", "uploadLabel", "languageDropdown", "bodyTextarea", "bodyCount", "headerInput", "headerCount", "footerInput",
            "footerCount", "buttonComponentContainer", "zeroTap", "oneTap", "copyCode", "zeroTapDetails", "appSetup", "expiryTimeWrapper",
            "expiryCheckbox", "MediaSampleWrapper", "sampleHeaderValue", "headerVariableSample", "headerSampleError", "submitReviewBtn",
            "ButtonWrapper", "ContentWrapper", "HeaderWrapper", "dropdownMedia", "AllowCategoryChange", "limitedOfferInput", "fileError",
            "previewOrderDetails", "OrderDetilsMedia", "previewHeaderMedia", "FooterWrapper", "carouselComponent", "LimitedTimeOfferWrapper"
        ];
        ids.forEach(id => this.cache[id] = document.getElementById(id));
        this.cache.variableRadios = document.querySelectorAll('input[name="VariableType"]');
        this.cache.mediaRadios = document.querySelectorAll('input[name="MediaSample"]');
        this.cache.partialLinks = document.querySelectorAll('.load-partial');
        this.cache.multiProductMessage = document.getElementById("multiProductMessage");
        this.cache.catalogueMessage = document.getElementById("catalogueMessage");
        this.cache.mediaPreview = document.getElementById("mediaPreview");
        this.cache.submitBtn = document.getElementById("submitReviewBtn");
    },

    bindEvents() {
        this.onInput("TemplateName", this.updateTemplateName.bind(this));
        this.onInput("headerInput", () => { this.updateCharCount("headerInput", "headerCount"); this.toggleHeaderVariableSample(); this.updateHeaderPreview(); });
        this.onInput("footerInput", () => { this.updateCharCount("footerInput", "footerCount"); this.updateFooterPreview(); });
        this.onInput("sampleHeaderValue", () => {
            this.validateHeaderSample();
            this.validateFormFields();
        });

        this.cache.bodyTextarea?.addEventListener("input", () => {
            const t = this.cache.bodyTextarea;
            if (t.value.endsWith("{{")) {
                const used = [...t.value.matchAll(/\{\{(\d+)\}\}/g)].map(m => +m[1]);
                const next = used.length ? Math.max(...used) + 1 : 1;
                t.value = t.value.slice(0, -2) + `{{${next}}}`;
                t.setSelectionRange(t.value.length, t.value.length);
            }
            this.updateBodyPreview();
            this.toggleBodyVariableSample();
            this.validateBodySamples();
            this.updateCharCount("bodyTextarea", "bodyCount");
        });
        this.cache.variableRadios.forEach(r => r.addEventListener("change", this.updateVariableDropdown.bind(this)));
        this.cache.mediaRadios.forEach(r => r.addEventListener("change", this.handleMediaSelection.bind(this)));
        [this.cache.zeroTap, this.cache.oneTap, this.cache.copyCode].forEach(r => r?.addEventListener("change", this.toggleZeroTapDetails.bind(this)));
        this.cache.expiryCheckbox?.addEventListener("change", this.toggleZeroTapDetails.bind(this));
        this.cache.multiProductMessage?.addEventListener("change", this.toggleHeaderField.bind(this));
        this.cache.catalogueMessage?.addEventListener("change", this.toggleMediaSample.bind(this));
        this.setupButtonPartialLoading();

        let debounceTimer;
        this.cache.TemplateName?.addEventListener("keyup", () => {
            this.liveSanitizeAndCount();
            clearTimeout(debounceTimer);
            debounceTimer = setTimeout(() => { this.checkTemplateNameExists(); }, 500);
        });
        this.cache.TemplateName?.addEventListener("blur", () => { this.checkTemplateNameExists(); });
        this.cache.TemplateName?.addEventListener("input", () => this.validateFormFields());
        this.cache.bodyTextarea?.addEventListener("input", () => this.validateFormFields());
        const wabaSelect = document.querySelector("#WABABusinessId");
        if (wabaSelect && wabaSelect.offsetParent !== null) {
            wabaSelect.addEventListener("change", () => this.validateFormFields());
        }
        document.getElementById("limitedOfferInput")?.addEventListener("input", () => {
            this.validateFormFields();
        });
        this.cache.submitBtn?.addEventListener("click", () => { this.saveTemplate(); });
    },

    onInput(id, handler) { const el = this.cache[id]; if (el) el.addEventListener("input", handler); },

    setComponentValues() {
        const componentJson = document.getElementById("ComponentData")?.value;
        if (!componentJson) return;

        try {
            const parsedData = JSON.parse(componentJson);
            const components = parsedData.components || [];
            components.forEach(component => {
                switch (component.type) {
                    case "HEADER":
                        if (this.cache.headerInput) {
                            this.cache.headerInput.value = component.text || "";
                            this.updateCharCount("headerInput", "headerCount");
                            this.updateHeaderPreview?.();

                            const hasHeaderVar = component.text?.includes("{{1}}");
                            this.toggleHeaderVariableSample();
                            if (hasHeaderVar && component.example?.header_text?.[0] && this.cache.sampleHeaderValue) {
                                this.cache.sampleHeaderValue.value = component.example.header_text[0];
                            }
                            this.validateHeaderSample();

                            const MediaURLData = (document.getElementById("MediaURL")?.value || "").trim();
                            let mediaType = component.format || "";

                            this.uploadedMediaUrl = MediaURLData;                         
                            // Detect type if not provided
                            if (mediaType) {
                                if (/\.(jpg|jpeg|png|gif)$/i.test(MediaURLData)) mediaType = "Image";
                                else if (/\.(mp4|webm|ogg)$/i.test(MediaURLData)) mediaType = "Video";
                                else if (/\.(pdf|docx?|pptx?|xls|xlsx|txt)$/i.test(MediaURLData)) mediaType = "Document";
                            }
                            if (mediaType && MediaURLData) {
                                this.uploadedMediaType = mediaType;
                                const optionInput = document.querySelector(`.dropdown-menu input[name="MediaSample"][value="${mediaType}"]`);
                                if (optionInput) {
                                    optionInput.checked = true;
                                    const fakeEvent = { target: optionInput };
                                    this.handleMediaSelection(fakeEvent);
                                }
                            }
                        }
                        break;

                    case "BODY":
                        if (this.cache.bodyTextarea) {
                            this.cache.bodyTextarea.value = component.text || "";
                            this.updateCharCount("bodyTextarea", "bodyCount");
                            this.updateBodyPreview?.();
                            this.toggleBodyVariableSample();
                            const firstExampleRow = component.example?.body_text?.[0] || [];

                            firstExampleRow.forEach((sampleValue, index) => {
                                const inputId = `sampleBodyVar${index + 1}`;
                                const inputEl = document.getElementById(inputId);
                                if (inputEl) {
                                    inputEl.value = sampleValue;
                                }
                            });

                            this.validateBodySamples();
                        }
                        break;

                    case "FOOTER":
                        if (this.cache.footerInput) {
                            this.cache.footerInput.value = component.text || "";
                            this.updateCharCount("footerInput", "footerCount");
                            this.updateFooterPreview?.();
                        }
                        break;
                    case "BUTTONS": {
                        const quickReplySection = document.getElementById("quickReplySection");
                        const callToActionSection = document.getElementById("callToActionSection");

                        quickReplySection?.classList.add("d-none");
                        callToActionSection?.classList.add("d-none");

                        const clickAndSet = (type, setter) => {
                            return new Promise((resolve) => {
                                const link = Array.from(this.cache.partialLinks || [])
                                    .find(l => l.dataset.view === type);
                                if (!link) return resolve();

                                link.dispatchEvent(new Event("click", { bubbles: true }));

                                setTimeout(() => {
                                    const wrapper = document.querySelector(
                                        `#quickReplyContainer [data-type="${type}"]:last-child, #callToActionContainer [data-type="${type}"]:last-child`
                                    );

                                    if (!wrapper) return resolve();

                                    const setVal = (selector, val, mode = "value") => {
                                        const el = wrapper.querySelector(selector);
                                        if (el) {
                                            if (mode === "checked") el.checked = !!val;
                                            else el.value = val || "";
                                            el.dispatchEvent(new Event("input", { bubbles: true }));
                                            el.dispatchEvent(new Event("change", { bubbles: true }));
                                        }
                                    };

                                    setter(setVal, wrapper);
                                    resolve();
                                }, 150);
                            });
                        };

                        (async () => {
                            for (const [index, btn] of (component.buttons || []).entries()) {
                                switch (btn.type) {
                                    case "QUICK_REPLY":                                    
                                            await clickAndSet("Custom", (setVal, wrapper) => {
                                            setVal('#quickReplyInput', btn.text || '');
                                        });
                                        break;

                                    case "PHONE_NUMBER":
                                        await clickAndSet("CallPhone", (setVal, wrapper) => {
                                            const { phone_number: phone, text } = btn;
                                            if (!phone) return;
                                            setVal('#CallPhoneinput', text || '');
                                            const countrySelect = wrapper.querySelector('#CallPhoneContainer select.form-select');
                                            if (countrySelect) {
                                                const option = [...countrySelect.options].find(o => {
                                                    const match = o.text.match(/\+(\d+)/);
                                                    return match && phone.startsWith(`+${match[1]}`);
                                                });
                                                if (option) {
                                                    countrySelect.value = option.value;
                                                    countrySelect.dispatchEvent(new Event("change", { bubbles: true }));
                                                }
                                            }
                                            setVal('#CallPhoneContainer input[type="tel"]', phone);
                                        });
                                        break;
                                  
                                    case "URL":
                                        await clickAndSet("VisitWebsite", (setVal, wrapper) => {
                                            setVal('#VisitWebsiteinput', btn.text?.trim() || '');
                                            setVal('.website-url', btn.url);

                                            const urlTypeEl = wrapper.querySelector('select.form-select');
                                            if (urlTypeEl) {
                                                const isDynamic = /\{\{\d+\}\}/.test(btn.url || "");
                                                urlTypeEl.value = isDynamic ? "Dynamic" : "Static";
                                                urlTypeEl.dispatchEvent(new Event("change", { bubbles: true }));

                                                // sample input
                                                const sampleWrapper = wrapper.querySelector('#sampleUrlWrapper');
                                                const sampleInput = wrapper.querySelector('#sampleUrlInput');
                                                if (isDynamic && sampleWrapper && sampleInput) {
                                                    sampleWrapper.classList.remove('d-none');
                                                    sampleWrapper.style.display = 'block';
                                                    if (btn.example && btn.example.length > 0) {
                                                        setVal('#sampleUrlInput', btn.example[0]);
                                                    }
                                                }
                                            }
                                            setVal('#trackConversions', btn?.messaging?.is_conversion_tracking_enabled, "checked");
                                        });
                                        break;

                                    case "VOICE_CALL": 
                                        await clickAndSet("CallWhatsApp", (setVal, wrapper) => {                                        
                                            setVal('#CallWhatsAppinput', btn.text || '');                                        
                                        });
                                        break;

                                    case "FLOW": 
                                        await clickAndSet("CompleteFlow", (setVal, wrapper) => {
                                            setVal('#CompleteFlowinput', btn.text || '');
                                            if (btn.flow_id) {
                                                setVal('#flowId', btn.flow_id);
                                            }
                                        });
                                        break;

                                    case "COPY_CODE":
                                        await clickAndSet("CopyCode", (setVal, wrapper) => {
                                            setVal('#CopyCodeinput', btn.text || '');
                                            if (btn.example && btn.example.length > 0) {
                                                setVal('#couponCodeInput', btn.example[0] || '');
                                            }
                                        });
                                        break;
                                }
                            }
                        })();
                        break;
                    }

                }
            });
        } catch (e) {
            console.error("Component JSON Parse Error:", e);
        }
    },

    enforceDetailsRules() {
        const { headerInput, mediaRadios, mediaSampleDropdown, mediaUploadContainer } = this.cache;
        const hide = id => document.getElementById(id)?.classList.add("d-none");

        if (window.typeName === "OrderStatus") {
            hide("headerInput") || hide("MediaSampleWrapper") || hide("ButtonWrapper");
        }
        if (window.typeName === "OrderDetails") {
            headerInput.disabled = true;
            headerInput.classList.add("bg-light");

            mediaRadios.forEach(r => {
                r.checked = r.value === "Image";
                r.disabled = r.value !== "Image";
            });

            Object.assign(mediaSampleDropdown, {
                textContent: "Image",
                className: "form-select text-start disabled bg-light text-muted"
            });
            mediaSampleDropdown.style.pointerEvents = "none";
            mediaUploadContainer.classList.remove("d-none");
            document.getElementById("previewHeaderMedia")?.classList.add("d-none");
            document.getElementById("previewOrderDetails")?.style.removeProperty("display");
            this.renderMediaUploadUI("Image");
        }

        if (window.typeName === "OneTimePasscode") {
            this.cache.ContentWrapper?.classList.add("d-none");
        }

        if (window.typeName === "LimitedTimeOffer") {
            this.cache.headerInput?.closest(".form-group")?.classList.add("d-none");
            this.cache.dropdownMedia?.classList.add("d-none");
            this.cache.FooterWrapper?.classList.add("d-none");
            this.cache.LimitedTimeOfferWrapper?.style.removeProperty("display");

            const t = this.cache.bodyTextarea;
            const c = this.cache.bodyCount;
            if (t && c) {
                t.setAttribute("maxlength", "600");
                c.textContent = `${t.value.length}/600`;
            }

            const ltoRadio = document.getElementById("ltoMediaRadio");
            ltoRadio?.classList.remove("d-none");
            ltoRadio?.style.removeProperty("display");
            const waitForCouponInput = () => {
                const couponInput = document.getElementById("couponCodeInput"); 
                if (!couponInput) {
                    setTimeout(waitForCouponInput, 100);
                    return;
                }

                const offerInput = this.cache.limitedOfferInput;
                const previewHeaderLTO = document.getElementById("previewHeaderLTO");
                const offerText = offerInput?.value || "";
                const couponCode = couponInput?.value || "";

                if (previewHeaderLTO) {
                    previewHeaderLTO.innerHTML = `
                <div class="d-flex align-items-center bg-white shadow-sm rounded p-2" style="max-width: 300px;">
                    <div class="me-2 d-flex align-items-center justify-content-center" style="background-color: #00C851; border-radius: 50%; width: 40px; height: 40px;">
                        <i class="bi bi-gift-fill text-white fs-5"></i>
                    </div>
                    <div>
                        <div class="fw-bold text-dark" id="previewOfferText">${offerText}</div>
                        <div class="text-muted small" id="previewExpiryText">Offer ends on XXX</div>
                        <div class="fw-semibold text-primary small">Code <span id="previewCouponCode">${couponCode}</span></div>
                    </div>
                </div>
            `;

                    offerInput?.addEventListener("input", () => {
                        document.getElementById("previewOfferText").textContent = offerInput.value || "";
                    });

                    couponInput.addEventListener("input", () => {
                        document.getElementById("previewCouponCode").textContent = couponInput.value || "";
                    });
                }
            };
            waitForCouponInput();
        }
        if (window.typeName === "Carousel") {
            this.cache.HeaderWrapper?.classList.add("d-none");
            this.cache.FooterWrapper?.classList.add("d-none");
            this.cache.ButtonWrapper?.classList.add("d-none");
            this.cache.MediaSampleWrapper?.classList.add("d-none");
            if (this.cache.carouselComponent) {
                this.cache.carouselComponent.style.display = "block";
            }
        }
    },

    updateHeaderPreview() { const input = this.cache.headerInput?.value.trim(); const previewEl = document.getElementById("previewHeader"); if (previewEl) previewEl.textContent = input || "Header"; },

    updateBodyPreview() { const input = this.cache.bodyTextarea?.value.trim(); const previewEl = document.getElementById("previewBody"); if (previewEl) previewEl.textContent = input || "Body"; },

    updateFooterPreview() { const input = this.cache.footerInput?.value.trim(); const previewEl = document.getElementById("previewFooter"); if (previewEl) previewEl.textContent = input || "Footer"; },

    updateHeaderMediaPreview(type, event) {
        let url, name, file;
        const { previewHeaderMedia, previewOrderDetails, OrderDetilsMedia } = this.cache;

        if (this.uploadedMediaUrl && !event?.target?.files?.length) {
            url = this.uploadedMediaUrl;
            name = url.split("/").pop();
        } else {
            file = event?.target?.files?.[0];
            if (!file) return;
            url = URL.createObjectURL(file);
            name = file.name;
        }

        const renderPreview = (target, type) => {
            if (type === "Image")
                return `<img src="${url}" class="rounded ${target === "header" ? "img-fluid" : ""}" 
                        style="${target === "order" ? "width:50px;" : "width:100%; max-height:150px;"}" alt="${name}" />`;
            if (type === "Video")
                return `<video ${target === "order" ? 'width="50" height="50"' : ''} controls>
                        <source src="${url}" type="${file?.type || "video/mp4"}"></video>`;
            if (type === "Document")
                return `<div class="p-2 bg-light border rounded d-inline-block">📄 ${name}</div>`;
            return "";
        };

        if (window.typeName === "OrderDetails" && OrderDetilsMedia) {
            OrderDetilsMedia.innerHTML = renderPreview("order", type);
            previewHeaderMedia?.classList.add("d-none");
            previewOrderDetails?.style.removeProperty("display");
        } else {
            previewHeaderMedia.innerHTML = renderPreview("header", type);
            previewHeaderMedia?.classList.remove("d-none");
            previewOrderDetails?.style.setProperty("display", "none");
        }
    },

    liveSanitizeAndCount() {
        const input = this.cache.TemplateName;
        const charCount = this.cache.templateNameChar;
        if (!input) return;
        input.value = input.value.replace(/\s+/g, "_").replace(/[^a-zA-Z0-9_]/g, "");
        charCount.textContent = input.value.length;
    },

    checkTemplateNameExists() {
        const input = this.cache.TemplateName;
        const errorDiv = document.getElementById("TemplateNameError");
        const category = document.getElementById("Category")?.value;
        if (!input) return;
        const templateName = input.value.trim();
        if (templateName.length < 3 || !category) return;
        errorDiv.style.display = "none";
        input.classList.remove("invalid");
        $.ajax({
            url: '/WAMessage/WATemplate/CheckTemplateName',
            type: 'GET',
            data: { name: templateName, category: category },
            success: (response) => {
                if (response.exists) {
                    errorDiv.textContent = "Template name already exists.";
                    errorDiv.style.display = "block";
                    input.classList.add("invalid");
                }
            },
            error: () => { console.error('Error checking template name'); }
        });
    },

    toggleHeaderField() {
        const input = this.cache.headerInput;
        const disabled = this.cache.multiProductMessage?.checked;
        if (input) {
            input.disabled = disabled;
            input.classList.toggle("bg-light", disabled);
            input.classList.toggle("text-muted", disabled);
        }
    },

    toggleMediaSample() {
        const isCatalogue = this.cache.catalogueMessage?.checked;
        if (this.cache.MediaSampleWrapper) this.cache.MediaSampleWrapper.style.display = isCatalogue ? "none" : "";
        if (this.cache.HeaderWrapper) this.cache.HeaderWrapper.style.display = isCatalogue ? "none" : "";
    },

    toggleZeroTapDetails() {
        const { zeroTap, oneTap, copyCode, zeroTapDetails, appSetup, expiryTimeWrapper } = this.cache;
        zeroTapDetails.style.display = zeroTap?.checked ? "block" : "none";
        appSetup.style.display = (zeroTap?.checked || oneTap?.checked) ? "block" : "none";
        expiryTimeWrapper.style.display = this.cache.expiryCheckbox?.checked ? "block" : "none";

        const copyCodeSection = document.getElementById("copyCodeSection");
        if (copyCodeSection) copyCodeSection.style.display = copyCode?.checked ? "none" : "block";
    },

    updateTemplateName() {
        const t = this.cache.TemplateName;
        const len = t.value.length;
        this.cache.templateNameChar.textContent = len;
        const showError = len === 0;
        this.cache.TemplateNameError.style.display = showError ? "block" : "none";
        t.classList.toggle("invalid", showError);
        this.cache.templateWarningIcon.style.display = showError ? "inline" : "none";
    },

    updateVariableDropdown(e) {
        this.cache.variableTypeDropdown.textContent = e.target.parentElement.textContent.trim();
    },

    handleMediaSelection(e) {
        const selected = e?.target?.value || this.uploadedMediaType || 'None';
        const isNone = selected === 'None';
        this.cache.mediaSampleDropdown.textContent = e.target.parentElement.textContent.trim();
        this.cache.mediaUploadContainer.classList.toggle('d-none', isNone);

        // Get header elements
        const headerInputs = this.cache.HeaderWrapper.querySelectorAll('input, textarea, select');
        const previewEl = document.getElementById("previewHeader");

        headerInputs.forEach(el => {
            el.disabled = !isNone;
            el.classList.toggle('disabled-header', !isNone);
            if (!isNone) el.value = ''; 
        });

        if (!isNone && previewEl) previewEl.textContent = " ";

        this.cache.mediaPreview.innerHTML = '';
        this.cache.fileError.innerHTML = '';
        document.getElementById("previewHeaderMedia").innerHTML = '';
        if (previewEl) previewEl.textContent = " ";
        headerInputs.forEach(el => el.value = ''); 

        if (!isNone) {
            this.renderMediaUploadUI(selected);
        }
    },

    renderMediaUploadUI(type) {
        debugger;
        const acceptMap = {
            Image: 'image/*', Video: 'video/*', Document: '.pdf,.doc,.docx,.xls,.xlsx,.txt'
        };
        const accept = acceptMap[type] || '*';

        this.cache.uploadLabel.innerHTML = `
        <label class='text-info' style='cursor: pointer;'>
         <i class="fa-solid fa-photo-film"></i>   choose <span class=" fw-bold"> ${type.toLowerCase()}</span> to upload
            <input type="file" name="mediaFile" class="d-none" accept="${accept}">
        </label>`;
        const fileInput = this.cache.uploadLabel.querySelector('input[type="file"]');
        fileInput?.addEventListener('change', async (e) => {
            const file = e.target.files[0];
            if (!file) return;
            const success = await this.validateAndUploadMediaFile(file, type);
            if (success) {
                this.previewSelectedFile(type, e);
                this.updateHeaderMediaPreview?.(type, e);
            }
        });
        if (this.uploadedMediaUrl && !fileInput?.files.length) {
            this.previewSelectedFile(type, null);
            this.updateHeaderMediaPreview(type, null);
        }
    },


    async validateAndUploadMediaFile(file, type) {
        const allowedTypes = {
            Image: ["image/jpeg", "image/png"],
            Video: ["video/mp4"],
            Document: [
                "application/pdf",
                "application/msword",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
            ]
        };
        const limits = { Image: 5, Video: 16, Document: 100 };
        const maxSize = limits[type] * 1024 * 1024;
        const validTypes = allowedTypes[type] || [];

        const fileError = this.cache.fileError;
        if (!this.successTimeout) this.successTimeout = null;

        const showMsg = (msg, color = "red", autoHide = false, clearInput = false, isLoading = false) => {
            fileError.style.display = "block";
            fileError.style.color = color;

            if (isLoading) {
                fileError.innerHTML = `
        <div class="d-flex align-items-center gap-2">
            <div class="spinner-border spinner-border-sm text-dark" role="status">
                <span class="visually-hidden">Loading...</span>
            </div>
            <span>${msg}</span>
        </div>
    `;
            } else {
                fileError.textContent = msg;
            }

            if (clearInput) {
                this.cache.uploadLabel.querySelector('input[type="file"]').value = "";
                this.cache.mediaPreview.innerHTML = "";
                document.getElementById("previewHeaderMedia")?.replaceChildren();
                this.uploadedMediaUrl = null;
            }

            if (autoHide) {
                clearTimeout(this.successTimeout);
                this.successTimeout = setTimeout(() => {
                    fileError.style.display = "none";
                    fileError.textContent = "";
                }, 10000);
            }
            return false;
        };

        const getVal = (sel) => document.querySelector(sel)?.value.trim();
        const wabaValue = getVal("input[type='hidden']#ExistWABABusinessId") ||
            (document.querySelector("#WABABusinessId")?.offsetParent
                ? getVal("select#WABABusinessId")
                : getVal("input[type='hidden']#WABABusinessId"));

        if (!wabaValue) return showMsg("❌ Please select WABA Account before uploading media.", "red", false, true);
        if (!validTypes.includes(file.type)) return showMsg(`❌ Invalid file type for: ${type}`, "red", false, true);
        if (file.size > maxSize) return showMsg(`❌ ${type} size must be less than ${limits[type]} MB.`, "red", false, true);

        const formData = new FormData();
        formData.append("mediaFile", file);
        formData.append("fileType", type);
        formData.append("originalFileName", file.name);
        formData.append("WABABusinessId", wabaValue);

        try {
            showMsg("Uploading ⏳... please wait", "blue", false, false, true);

            const res = await fetch("/WAMessage/WATemplate/UploadMedia", { method: "POST", body: formData });
            if (!res.ok) throw new Error("Upload failed");

            const result = await res.json();
            if (result.status) {
                this.cache.uploadedMediaPath = result.url;
                showMsg("✅ Media uploaded successfully!", "green", true);
                return true;
            }
            return showMsg(`❌ ${result.message || "Upload failed."}`, "red", false, true);
        } catch {
            return showMsg("❌ An error occurred during upload.", "red", false, true);
        }
    },

    previewSelectedFile(type, event) {
        let url, name;
        const preview = this.cache.mediaPreview;

        if (this.uploadedMediaUrl && !event?.target?.files?.length) {
            url = this.uploadedMediaUrl;
            name = this.uploadedMediaUrl.split("/").pop();
        } else {
            const file = event?.target?.files?.[0];
            if (!file) return;
            url = URL.createObjectURL(file);
            name = file.name;
        }

        preview.innerHTML = `
        <div class="d-flex align-items-center gap-2 bg-light border rounded px-2 py-1 position-relative">
            <img src="${url}" alt="${name}" class="rounded object-fit-cover" style="width:36px;height:36px;">
            <span class="text-truncate" style="flex-grow:1;">${name}</span>
            <button type="button" class="btn btn-sm btn-link text-danger fs-5 lh-1 px-2">&times;</button>
        </div>
     <div class="d-flex align-items-center mt-2" id="mediaProgress" style="height: 8px;">
        <div class="progress flex-grow-1" style="height: 8px;">
            <div class="progress-bar progress-bar-striped progress-bar-animated bg-info" 
                 role="progressbar" style="width: 0%"></div>
        </div>
        <span id="progressText" class="ms-2">0%</span>
    </div>
        <small id="processingText" class="text-muted">Processing...</small>
    `;

        const progressBar = preview.querySelector(".progress-bar");
        const progressText = preview.querySelector("#progressText");
        const processingText = preview.querySelector("#processingText");
        let progress = 0;
        const interval = setInterval(() => {
            progress += (100 / 5); 
            if (progress >= 100) {
                progress = 100;
                clearInterval(interval);
                setTimeout(() => {
                    preview.querySelector("#mediaProgress")?.remove();
                    processingText?.remove();
                }, 500);
            }
            progressBar.style.width = progress + "%";
            // progressBar.textContent = Math.round(progress) + "%";
             progressText.textContent = Math.round(progress) + "%"; 
        }, 100);
        this.cache.mediaUploadContainer?.classList.add("d-none");
        const removeBtn = preview.querySelector("button");
        removeBtn?.addEventListener("click", () => {
            preview.innerHTML = '';
            this.cache.uploadLabel.querySelector('input[type="file"]').value = '';
            document.getElementById("previewHeaderMedia")?.replaceChildren();
            const orderMedia = document.getElementById("OrderDetilsMedia");
            if (orderMedia) {
                orderMedia.innerHTML = `
            <img class="rounded" style="width: 50px;" 
                 src="https://res.cloudinary.com/dukqjncca/image/upload/v1740549326/graident-ai-robot-vectorart_78370-4114_eguonc.avif" 
                 alt="default">
        `;
            }
            this.uploadedMediaUrl = null;
            this.cache.mediaUploadContainer?.classList.remove("d-none");
            const fileError = this.cache.fileError; 
            if (fileError) {
                fileError.style.display = "none";
                fileError.textContent = "";
            }
        });
    },

    updateCharCount(inputId, counterId) {
        const i = this.cache[inputId], c = this.cache[counterId];
        if (!i || !c) return;
        const len = i.value.length;
        const max = i.getAttribute("maxlength") || 1024;
        c.textContent = `${len}/${max}`;
    },

    updateAllCharCounts() {
        this.updateTemplateName();
        ["bodyTextarea", "headerInput", "footerInput"].forEach(id => {
            const counterId = id.replace("Textarea", "Count").replace("Input", "Count");
            this.updateCharCount(id, counterId);
        });
    },

    setupButtonPartialLoading() {
        const buttonLimits = {
            Custom: 10,
            VisitWebsite: 2,
            CallWhatsApp: 1,
            CallPhone: 1,
            CompleteFlow: 1,
            CopyCode: 1
        };

        const buttonCounts = Object.fromEntries(Object.keys(buttonLimits).map(type => [type, 0]));
        let buttonIndex = 0;

        const getTotalButtons = () => Object.values(buttonCounts).reduce((sum, val) => sum + val, 0);
        const addBtn = document.getElementById("addButtonDropdown");

        const previewIconMap = {
            Custom: { icon: "fa fa-reply", label: "Quick Reply" },
            VisitWebsite: { icon: "fa fa-external-link-alt", label: "Visit website" },
            CallWhatsApp: { icon: "fa fa-phone", label: "Call on WhatsApp" },
            CallPhone: { icon: "fa fa-phone", label: "Call phone number" },
            CompleteFlow: { icon: "fa fa-tasks", label: "View flow" },
            CopyCode: { icon: "fa fa-copy", label: "Copy offer code" }
        };

        // store preview items as objects by instance id
        const previewButtonTypes = [];

        function escapeHtml(unsafe) {
            return (unsafe + "")
                .replace(/&/g, "&amp;")
                .replace(/</g, "&lt;")
                .replace(/>/g, "&gt;")
                .replace(/"/g, "&quot;")
                .replace(/'/g, "&#039;");
        }

        const createPreviewButton = (id, viewType, label) => {
            if (!previewIconMap[viewType]) return;
            previewButtonTypes.push({
                id,
                type: viewType,
                label: label || previewIconMap[viewType].label
            });
            updatePreviewButtons();
        };

        const updatePreviewButtons = () => {
            const previewWrapper = document.getElementById("previewButton");
            if (!previewWrapper) return;

            previewWrapper.innerHTML = "";

            const visible = previewButtonTypes.slice(0, 2);
            visible.forEach(item => {
                const config = previewIconMap[item.type] || { icon: "", label: "Button" };
                const btn = document.createElement("button");
                btn.className = "btn btn-sm text-primary d-flex align-items-center gap-2 mt-1";
                btn.innerHTML = `<i class="${config.icon}"></i> ${escapeHtml(item.label || config.label)}`;
                previewWrapper.appendChild(btn);
            });

            if (previewButtonTypes.length > 2) {
                const moreBtn = document.createElement("button");
                moreBtn.className = "btn btn-sm text-primary d-flex align-items-center gap-2 mt-1";
                moreBtn.innerHTML = `<i class="fa fa-list"></i> See all options`;
                previewWrapper.appendChild(moreBtn);
            }
        };

        const removePreviewById = (id) => {
            const idx = previewButtonTypes.findIndex(p => p.id === id);
            if (idx !== -1) {
                previewButtonTypes.splice(idx, 1);
                updatePreviewButtons();
            }
        };

        const getButtonTextFromWrapper = (wrapper, viewType) => {
            const input = wrapper.querySelector("input.button-text, textarea.button-text");
            if (input) return input.value.trim() || (previewIconMap[viewType] && previewIconMap[viewType].label);
            const globalSelector = document.querySelector(`.button-text[data-type="${viewType}"]`);
            if (globalSelector) return globalSelector.value.trim() || (previewIconMap[viewType] && previewIconMap[viewType].label);
            return (previewIconMap[viewType] && previewIconMap[viewType].label) || "Button";
        };

        // helper: return true if any VISIBLE input/textarea/select inside button containers is empty
        const partialHasEmptyInputs = () => {
            const selectors = [
                "#quickReplyContainer input, #quickReplyContainer textarea, #quickReplyContainer select",
                "#callToActionContainer input, #callToActionContainer textarea, #callToActionContainer select"
            ];
            for (const sel of selectors) {
                const nodes = Array.from(document.querySelectorAll(sel));
                for (const el of nodes) {
                    if (el.offsetParent === null) continue; // not visible
                    if (el.tagName === "BUTTON") continue;
                    if (typeof el.value === "undefined") continue;
                    if ((el.value || "").toString().trim().length === 0) return true;
                }
            }
            return false;
        };

        (this.cache.partialLinks || []).forEach(link => {
            link.addEventListener("click", (e) => {
                e.preventDefault();
                const viewType = link.getAttribute("data-view");
                if (!viewType) return;

                // limit checks
                if ((buttonCounts[viewType] || 0) >= (buttonLimits[viewType] || 0)) {
                    const target = document.querySelector("#ErrorContainerId") || document.body;
                    if (this.showInlineError) this.showInlineError(target, `You can only add up to ${buttonLimits[viewType]} ${viewType} button${buttonLimits[viewType] > 1 ? 's' : ''}.`);
                    return;
                }

                if (getTotalButtons() >= 10) {
                    const errorTarget = document.querySelector("#ErrorContainerId") || document.body;
                    if (this.showInlineError) this.showInlineError(errorTarget, "You can only add up to 10 buttons.");
                    if (addBtn) {
                        addBtn.classList.add("disabled");
                        addBtn.setAttribute("disabled", "true");
                        addBtn.style.pointerEvents = "none";
                        addBtn.style.opacity = 0.6;
                    }
                    return;
                }

                // create wrapper
                const containerId = `buttonComponent_${buttonIndex++}`;
                const wrapperDiv = document.createElement("div");
                wrapperDiv.id = containerId;
                wrapperDiv.className = "position-relative border rounded p-3 bg-light shadow-sm mb-2";
                wrapperDiv.dataset.type = viewType;

                const closeBtn = document.createElement("button");
                closeBtn.type = "button";
                closeBtn.className = "btn-close position-absolute top-0 end-0 m-2";
                closeBtn.title = "Remove";
                closeBtn.addEventListener("click", () => {
                    wrapperDiv.remove();
                    buttonCounts[viewType] = Math.max(0, (buttonCounts[viewType] || 0) - 1);

                    link.classList.remove("disabled");
                    link.style.pointerEvents = "auto";
                    link.style.opacity = 1;

                    if (getTotalButtons() < 10 && addBtn) {
                        addBtn.classList.remove("disabled");
                        addBtn.removeAttribute("disabled");
                        addBtn.style.pointerEvents = "auto";
                        addBtn.style.opacity = 1;
                    }

                    const section = viewType === "Custom"
                        ? document.getElementById("quickReplySection")
                        : document.getElementById("callToActionSection");

                    const selector = viewType === "Custom"
                        ? '#quickReplyContainer [data-type="Custom"]'
                        : '#callToActionContainer [data-type]:not([data-type="Custom"])';

                    if (!document.querySelector(selector)) {
                        section?.classList.add("d-none");
                    }

                    removePreviewById(containerId);

                    // re-evaluate form validation
                    if (typeof this.validateFormFields === "function") this.validateFormFields();
                });

                wrapperDiv.appendChild(closeBtn);

                // place wrapper into appropriate container
                if (viewType === "Custom") {
                    document.getElementById("quickReplySection")?.classList.remove("d-none");
                    document.getElementById("quickReplyContainer")?.appendChild(wrapperDiv);
                } else {
                    document.getElementById("callToActionSection")?.classList.remove("d-none");
                    document.getElementById("callToActionContainer")?.appendChild(wrapperDiv);
                }

                // fetch partial HTML
                fetch(`/WAMessage/WATemplate/ButtonComponent?type=${viewType}`)
                    .then(res => {
                        if (!res.ok) throw new Error("Failed to fetch partial");
                        return res.text();
                    })
                    .then(html => {
                        wrapperDiv.insertAdjacentHTML("beforeend", html);
                        buttonCounts[viewType] = (buttonCounts[viewType] || 0) + 1;

                        if (this.initButtonCharCount) this.initButtonCharCount(wrapperDiv);
                        if (this.validateDuplicateButtons) {
                            this.validateDuplicateButtons("quickReplyContainer", "You can't enter the same text for multiple quick reply buttons");
                            this.validateDuplicateButtons("callToActionContainer", "You can't enter the same text for multiple call-to-action buttons");
                        }

                        // create preview instance and wire inputs
                        const initialLabel = getButtonTextFromWrapper(wrapperDiv, viewType);
                        createPreviewButton(containerId, viewType, initialLabel);

                        // Wire inputs: preview wiring + validation wiring
                        const inputs = wrapperDiv.querySelectorAll("input, textarea, select");
                        inputs.forEach(inputField => {
                            if (inputField.tagName === "BUTTON") return;

                            // preview wiring for .button-text (if present)
                            if (inputField.classList.contains("button-text")) {
                                if (!inputField.dataset.previewListenerAttached) {
                                    inputField.dataset.previewListenerAttached = "1";
                                    inputField.addEventListener("input", (ev) => {
                                        const newText = ev.target.value.trim();
                                        ev.target.classList.remove("is-invalid");
                                        wrapperDiv.querySelector(".duplicate-error")?.remove();
                                        if (this.validateDuplicateButtons) {
                                            this.validateDuplicateButtons("quickReplyContainer", "You can't enter the same text for multiple quick reply buttons");
                                            this.validateDuplicateButtons("callToActionContainer", "You can't enter the same text for multiple call-to-action buttons");
                                        }
                                        const idx2 = previewButtonTypes.findIndex(p => p.id === containerId);
                                        if (idx2 !== -1) {
                                            previewButtonTypes[idx2].label = newText || previewIconMap[viewType].label;
                                            updatePreviewButtons();
                                        }
                                    });
                                }
                            }

                            // validation wiring: input -> re-run validate and enforce partial-empty rule
                            const eventName = (inputField.tagName === "SELECT") ? "change" : "input";
                            const boundValidate = () => {
                                if (typeof this.validateFormFields === "function") this.validateFormFields();
                                const submitBtn = this.cache.submitBtn || document.getElementById("submitReviewBtn");
                                if (submitBtn) {
                                    if (partialHasEmptyInputs()) {
                                        submitBtn.setAttribute("disabled", "disabled");
                                    } else {
                                        // call validateFormFields again to set state based on other rules
                                        if (typeof this.validateFormFields === "function") this.validateFormFields();
                                    }
                                }
                            };
                            inputField.addEventListener(eventName, boundValidate);
                        });

                        // Special handling preserved:

                        if (viewType === "CallPhone") {
                            const input = wrapperDiv.querySelector('input[type="tel"]');
                            const dropdown = wrapperDiv.querySelector(".form-select");

                            const getCode = () => (dropdown?.value?.match(/\+\d+/) || [''])[0];
                            if (input) {
                                const formatInput = () => {
                                    let val = input.value.replace(/[^\d+]/g, '');
                                    if (val.indexOf('+') > 0) val = val.replace(/\+/g, '');
                                    input.value = val;
                                    const cleaned = val.replace(/\D/g, '');
                                    input.classList.toggle("is-valid", cleaned.length && cleaned.length <= 20);
                                    input.classList.toggle("is-invalid", !cleaned.length || cleaned.length > 20);
                                };

                                const injectCode = () => {
                                    const code = getCode();
                                    if (code && !input.value.startsWith(code)) {
                                        input.value = code;
                                        input.classList.add("is-valid");
                                        input.classList.remove("is-invalid");
                                    }
                                };

                                input.addEventListener("input", formatInput);
                                input.addEventListener("keydown", e => {
                                    if (input.selectionStart <= (getCode() || '').length && ["Backspace", "Delete"].includes(e.key)) e.preventDefault();
                                });
                                input.addEventListener("blur", () => {
                                    if (!input.value.startsWith(getCode())) injectCode();
                                });

                                dropdown?.addEventListener("change", () => {
                                    injectCode();
                                    input.focus();
                                });

                                injectCode();
                            }
                        }

                        if (viewType === "VisitWebsite") {
                            const w = wrapperDiv;
                            const dropdown = w.querySelector("select.form-select");
                            const urlInput = w.querySelector(".website-url");
                            const count = w.querySelector("#urlCount");
                            const badge = w.querySelector("#dynamicBadge");
                            const sampleWrap = w.querySelector("#sampleUrlWrapper");
                            const sampleInput = w.querySelector("#sampleUrlInput");
                            const error = w.querySelector("#sampleUrlError");

                            const isDynamic = () => dropdown?.value?.trim().toLowerCase() === "dynamic";
                            const hasVar = () => /{{\s*1\s*}}/.test(urlInput.value);

                            const toggle = () => {
                                count.textContent = `${urlInput.value.length}/2000`;
                                const showSample = isDynamic() && hasVar();
                                badge.classList.toggle("d-none", !isDynamic());
                                if (sampleWrap) {
                                    sampleWrap.classList.toggle("d-none", !showSample);
                                    sampleWrap.style.display = showSample ? "block" : "none";
                                }
                                if (error) error.classList.toggle("d-none", !(showSample && !sampleInput?.value.trim()));
                            };

                            dropdown?.addEventListener("change", toggle);
                            urlInput?.addEventListener("input", toggle);
                            sampleInput?.addEventListener("input", toggle);
                            dropdown?.dispatchEvent(new Event("change"));
                        }

                        const quickReplyDropdown = wrapperDiv.querySelector("#quickReplyDropdown");
                        const quickReplyInput = wrapperDiv.querySelector("#quickReplyInput");
                        if (quickReplyDropdown && quickReplyInput) {
                            quickReplyDropdown.addEventListener("change", () => {
                                const selected = quickReplyDropdown.value;
                                quickReplyInput.value = selected === "Preconfigured" ? "Configured response" : "Quick Reply";
                                const charCount = quickReplyInput.closest(".position-relative")?.querySelector(".char-count");
                                if (charCount) {
                                    const max = quickReplyInput.getAttribute("maxlength") || 25;
                                    charCount.textContent = `${quickReplyInput.value.length}/${max}`;
                                }
                                if (this.validateDuplicateButtons) this.validateDuplicateButtons("quickReplyContainer", "You can't enter the same text for multiple quick reply buttons");
                            });
                        }

                        // disable link if type limits reached
                        if ((buttonCounts[viewType] || 0) >= (buttonLimits[viewType] || 0)) {
                            link.classList.add("disabled");
                            link.style.pointerEvents = "none";
                            link.style.opacity = 0.6;
                        }

                        if (getTotalButtons() >= 10 && addBtn) {
                            addBtn.classList.add("disabled");
                            addBtn.setAttribute("disabled", "true");
                            addBtn.style.pointerEvents = "none";
                            addBtn.style.opacity = 0.6;
                        }

                        // after insertion, ensure form validation runs and partial-empty rule enforced
                        if (typeof this.validateFormFields === "function") this.validateFormFields();
                        const submitBtn = this.cache.submitBtn || document.getElementById("submitReviewBtn");
                        if (submitBtn && partialHasEmptyInputs()) submitBtn.setAttribute("disabled", "disabled");
                    })
                    .catch(err => {
                        console.error('Error loading component:', err);
                        wrapperDiv.innerHTML += `<div class="text-danger">Error loading button component.</div>`;
                    });
            });
        });

        // Auto add buttons for specific window.typeName states
        if (window.typeName === "Flows") {
            const completeFlowLink = Array.from(this.cache.partialLinks || [])
                .find(link => link.dataset.view === "CompleteFlow");
            completeFlowLink?.dispatchEvent(new Event("click", { bubbles: true }));
        }

        if (window.typeName === "LimitedTimeOffer") {
            const CopyCodeLink = Array.from(this.cache.partialLinks || [])
                .find(link => link.dataset.view === "CopyCode");
            const VisitWebsiteLink = Array.from(this.cache.partialLinks || [])
                .find(link => link.dataset.view === "VisitWebsite");

            if (CopyCodeLink) {
                CopyCodeLink.dispatchEvent(new Event("click", { bubbles: true }));

                setTimeout(() => {
                    const copyCodeContainer = document.getElementById("CopyCodeContainer");
                    if (copyCodeContainer) copyCodeContainer.style.display = "block";
                    const couponLabel = document.getElementById("couponLabel");
                    if (couponLabel && window.typeName === "LimitedTimeOffer") couponLabel.textContent = "Coupon Code";
                }, 100);
            }

            if (VisitWebsiteLink) {
                VisitWebsiteLink.dispatchEvent(new Event("click", { bubbles: true }));
            }

            if (addBtn) {
                addBtn.classList.add("disabled");
                addBtn.setAttribute("disabled", "true");
                const dropdownItems = addBtn.nextElementSibling?.querySelectorAll(".dropdown-item");
                dropdownItems?.forEach(item => {
                    item.classList.add("disabled");
                    item.setAttribute("tabindex", "-1");
                });
            }
        }
    },

    validateDuplicateButtons(containerId, errorMessage) {
        const inputs = document.querySelectorAll(`#${containerId} input.button-text`);
        const valueMap = {};
        let hasDuplicate = false;

        inputs.forEach(input => {
            const val = input.value.trim();
            const wrapper = input.closest(".position-relative");

            if (val) {
                if (valueMap[val]) {
                    hasDuplicate = true;
                    input.classList.add("is-invalid");

                    let errorMsgEl = wrapper.querySelector(".duplicate-error");
                    if (!errorMsgEl) {
                        errorMsgEl = document.createElement("div");
                        errorMsgEl.className = "text-danger small mt-1 duplicate-error";
                        errorMsgEl.textContent = errorMessage;
                        wrapper.appendChild(errorMsgEl);
                    }
                } else {
                    valueMap[val] = true;
                    input.classList.remove("is-invalid");

                    const errorMsgEl = wrapper.querySelector(".duplicate-error");
                    if (errorMsgEl) errorMsgEl.remove();
                }
            }
        });

        return hasDuplicate;
    },

    showInlineError(targetElement, message) {
        if (!targetElement) return;
        const existingError = targetElement.querySelector('.inline-error');
        if (existingError) existingError.remove();
        const errorDiv = document.createElement('div');
        errorDiv.className = 'inline-error text-danger mt-1 small';
        errorDiv.textContent = message;
        targetElement.appendChild(errorDiv);
    },

    initButtonCharCount(container) {
        const inputs = container.querySelectorAll(".button-text");
        inputs.forEach(input => {
            const maxLength = parseInt(input.getAttribute("maxlength"));
            const charCountElem = input.closest(".position-relative")?.querySelector(".char-count");

            if (!charCountElem) return;

            const updateCharCount = () => {
                const length = input.value.length;
                charCountElem.textContent = `${length}/${maxLength}`;
            };

            input.addEventListener("input", updateCharCount);
            updateCharCount();
        });
    },
    
    addHeaderVariable() {
        const input = this.cache.headerInput;
        if (!input.value.includes("{{1}}")) {
            input.value += (input.value && !input.value.endsWith(' ') ? ' ' : '') + "{{1}}";
            this.updateCharCount("headerInput", "headerCount");

            const sampleInput = this.cache.sampleHeaderValue;
            if (sampleInput) {
                sampleInput.value = "";
            }

            this.toggleHeaderVariableSample();
            this.validateHeaderSample();
            this.validateFormFields();

            const btn = document.querySelector(".variable-button");
            if (btn) {
                btn.classList.add("disabled");
                btn.style.pointerEvents = "none";
                btn.style.opacity = "0.6";
            }

            this.cache.submitBtn?.setAttribute("disabled", "disabled");
        }
    },

    toggleHeaderVariableSample() {
        const { headerInput } = this.cache;
        const wrap = document.getElementById("VariableSample"),
            headerBlock = document.getElementById("headerVariableSample"),
            bodyBlock = document.getElementById("BodyVariableSample"),
            sampleInput = this.cache.sampleHeaderValue;

        if (!headerInput || !wrap || !headerBlock || !bodyBlock) return;

        const headerHasVar = headerInput.value.includes("{{1}}");
        headerBlock.style.display = headerHasVar ? "block" : "none";
        const bodyHasVars = bodyBlock.querySelectorAll("input[placeholder]").length > 0;
        bodyBlock.style.display = bodyHasVars ? "block" : "none";
        wrap.style.display = (headerHasVar || bodyHasVars) ? "block" : "none";
        const btn = document.querySelector("#HeaderWrapper .variable-button");
        if (btn) {
            btn.classList.toggle("disabled", headerHasVar);
            btn.style.pointerEvents = headerHasVar ? "none" : "auto";
            btn.style.opacity = headerHasVar ? "0.6" : "1";
        }

        if (!headerHasVar && sampleInput) {
            sampleInput.value = "";
        }

        this.validateFormFields();
    },

    validateHeaderSample() {
        const hasVariable = this.cache.headerInput?.value.includes("{{1}}");
        const sample = this.cache.sampleHeaderValue;
        const error = this.cache.headerSampleError;
        const submitBtn = this.cache.submitBtn;

        if (!sample || !error || !submitBtn) return;

        if (!hasVariable) {
            sample.classList.remove("is-invalid");
            error.style.display = "none";
            error.textContent = "";
            return;
        }

        const isEmpty = !sample.value.trim();
        sample.classList.toggle("is-invalid", isEmpty);
        error.style.display = isEmpty ? "block" : "none";
        error.textContent = isEmpty ? "Add sample text" : "";

        if (isEmpty) {
            submitBtn.setAttribute("disabled", "disabled");
        } else {
            submitBtn.removeAttribute("disabled");
        }
    },

    addBodyVariable() {
        const t = this.cache.bodyTextarea, c = document.getElementById("bodyVariableSamples");
        if (!t || !c) return;
        const used = [...t.value.matchAll(/\{\{(\d+)\}\}/g)].map(m => +m[1]);
        const next = used.length ? Math.max(...used) + 1 : 1;
        t.value += (t.value && !t.value.endsWith(' ') ? ' ' : '') + `{{${next}}}`;
        // Let input handler take care of rendering sample
        t.dispatchEvent(new Event('input'));
    },

    toggleBodyVariableSample() {
        const t = this.cache.bodyTextarea,
            wrap = document.getElementById("VariableSample"),
            bodyBlock = document.getElementById("BodyVariableSample"),
            headerBlock = document.getElementById("headerVariableSample"),
            c = document.getElementById("bodyVariableSamples");

        if (!t || !wrap || !bodyBlock || !c) return;

        const matches = [...t.value.matchAll(/\{\{(\d+)\}\}/g)].map(m => +m[1]);
        const unique = [...new Set(matches)].sort((a, b) => a - b);

        bodyBlock.style.display = unique.length ? "block" : "none";

        // Keep wrapper visible if header OR body has variables
        const headerHasVar = headerBlock && headerBlock.style.display === "block";
        wrap.style.display = (headerHasVar || unique.length) ? "block" : "none";

        // Remove fields that are no longer needed
        [...c.children].forEach(child => {
            const input = child.querySelector("input[id^='sampleBodyVar']");
            if (input) {
                const index = parseInt(input.id.replace("sampleBodyVar", ""), 10);
                if (!unique.includes(index)) {
                    child.remove();
                }
            }
        });
        // Add missing sample fields
        unique.forEach(i => {
            const id = `sampleBodyVar${i}`;
            if (!document.getElementById(id)) {
                c.insertAdjacentHTML("beforeend", `
                <div class="d-flex align-items-center gap-2 mb-2">
                    <input type="text" class="form-control form-control-sm w-auto" value="{{${i}}}" readonly style="width: 100px;" disabled />
                    <div class="flex-grow-1 position-relative">
                        <input type="text" class="form-control form-control-sm" id="${id}" placeholder="Enter content for {{${i}}}" />
                    </div>
                </div>`);
                c.querySelector(`#${id}`).addEventListener("input", () => this.validateBodySamples());
            }
        });

        this.validateBodySamples();
    },

    validateBodySamples() {
        document.querySelectorAll("#BodyVariableSample input[placeholder^='Enter content for']").forEach(input => {
            const wrap = input.closest(".position-relative"),
                value = input.value.trim(),
                error = wrap?.querySelector(".invalid-feedback");

            if (value === "") {
                input.classList.add("is-invalid");
                if (!error) {
                    const err = document.createElement("div");
                    err.className = "invalid-feedback";
                    err.innerText = "Add sample text";
                    wrap.appendChild(err);
                }
            } else {
                input.classList.remove("is-invalid");
                error?.remove();
            }
        });
        this.validateFormFields();
    },

    getBodyVariables() {
        const vars = [];
        document.querySelectorAll("#bodyVariableSamples input[id^='sampleBodyVar']").forEach(input => {
            const value = input.value.trim();
            if (value) vars.push(value);
        });
        return vars;
    },

    validateFormFields() {
        const nameInput = this.cache.TemplateName;
        const bodyInput = this.cache.bodyTextarea;
        const submitBtn = this.cache.submitBtn;
        const sampleHeaderValue = this.cache.sampleHeaderValue;

        const isNameFilled = nameInput && nameInput.value.trim().length > 0;
        const isBodyRequired = bodyInput && bodyInput.offsetParent !== null;
        const isBodyFilled = bodyInput && bodyInput.value.trim().length > 0;

        const issampleHeaderValueRequired = sampleHeaderValue && sampleHeaderValue.offsetParent !== null;
        const issampleHeaderValueFilled = sampleHeaderValue && sampleHeaderValue.value.trim().length > 0;

        const bodyInputs = document.querySelectorAll("#BodyVariableSample input[placeholder^='Enter content for']");
        const allBodyValid = Array.from(bodyInputs).every(input => input.value.trim() !== "");

        const wabaSelect = document.querySelector("select#WABABusinessId");
        const isWabaVisible = wabaSelect && wabaSelect.offsetParent !== null;
        const isWabaDisabled = wabaSelect && wabaSelect.disabled;
        const isWabaValid = isWabaDisabled || !isWabaVisible || (wabaSelect.value && wabaSelect.value.trim() !== "");

        const limitedOfferInput = document.getElementById("limitedOfferInput");
        const isLimitedOfferVisible = limitedOfferInput && limitedOfferInput.offsetParent !== null;
        const isLimitedOfferFilled = !isLimitedOfferVisible || (limitedOfferInput.value && limitedOfferInput.value.trim() !== "");

        const partialHasEmptyInputs = () => {
            const selectors = [
                "#quickReplyContainer input, #quickReplyContainer textarea, #quickReplyContainer select",
                "#callToActionContainer input, #callToActionContainer textarea, #callToActionContainer select"
            ];
            for (const sel of selectors) {
                const nodes = Array.from(document.querySelectorAll(sel));
                for (const el of nodes) {
                    if (el.offsetParent === null) continue;
                    if (el.tagName === "BUTTON") continue;
                    if (typeof el.value === "undefined") continue;
                    if ((el.value || "").toString().trim().length === 0) return true;
                }
            }
            return false;
        };

        const isFormValid =
            isNameFilled &&
            (!isBodyRequired || isBodyFilled) &&
            (!issampleHeaderValueRequired || issampleHeaderValueFilled) &&
            isLimitedOfferFilled &&
            isWabaValid &&
            allBodyValid &&
            !partialHasEmptyInputs();

        if (isFormValid) {
            submitBtn.removeAttribute("disabled");
        } else {
            submitBtn.setAttribute("disabled", "disabled");
        }
    },

    buildComponents() {
        const components = [];
        const getVal = (selector) => document.querySelector(selector)?.value.trim();
        const fileName = document.querySelector("input[name='mediaFile']")?.files[0]?.name;
        const { TemplateName, languageDropdown, headerInput, sampleHeaderValue, bodyTextarea, footerInput } = this.cache;

        const templateName = TemplateName?.value.trim().toLowerCase().replace(/\s+/g, "_");
        const language = languageDropdown?.value || "en_US";
        const category = getVal("input[name='Categorytext']");
        const templateType = getVal("input[name='TemplateType']");
        const mediaType = getVal("input[name='MediaSample']:checked") || "None";
        const allowCategoryChange = this.cache.AllowCategoryChange?.checked ? "true" : "false";
        // HEADER
        if (mediaType !== "None" && fileName) {
            components.push({ type: "HEADER", format: mediaType.toUpperCase(), example: { header_handle: [fileName] } });
        } else if (headerInput?.value.trim()) {
            components.push({
                type: "HEADER",
                format: "TEXT",
                text: headerInput.value.trim(),
                ...(sampleHeaderValue?.value.trim() ? { example: { header_text: [sampleHeaderValue.value.trim()] } } : {})
            });
        }

        // Special handling for OneTimePasscode
        if (templateType === "OneTimePasscode") {
            // BODY (with add_security_recommendation)
            const addSecurity = document.querySelector("#securityRecommendation")?.checked;
            components.push({
                type: "BODY",
                add_security_recommendation: !!addSecurity
            });

            // FOOTER (optional code_expiration_minutes)
            const expiryChecked = document.querySelector("#expiryCheckbox")?.checked;
            if (expiryChecked) {
                const minutes = parseInt(document.querySelector("#expiryTimeWrapper input[type='number']")?.value || "0", 10);
                if (minutes > 0) {
                    components.push({
                        type: "FOOTER",
                        code_expiration_minutes: minutes
                    });
                }
            }

            // BUTTONS (OTP Copy Code button)
            const copyText = document.querySelector("#copyCodeInput")?.value.trim() || "Copy code";
            components.push({
                type: "BUTTONS",
                buttons: [{
                    type: "OTP",
                    otp_type: "COPY_CODE",
                    text: copyText
                }]
            });

        } else {

            if (templateType === "LimitedTimeOffer") {
                const ltoText = document.querySelector("#limitedOfferInput")?.value.trim();
                const hasExpiration = document.querySelector("#offerExpiresCheckbox")?.checked || false;

                if (ltoText) {
                    components.push({
                        type: "limited_time_offer",
                        limited_time_offer: {
                            text: ltoText,
                            has_expiration: hasExpiration
                        }
                    });
                }
            }
            // BODY (standard body with variables)
            const bodyText = bodyTextarea?.value.trim();
            if (bodyText) {
                const bodyVars = Object.values(this.getBodyVariables());
                components.push({
                    type: "BODY",
                    text: bodyText,
                    ...(bodyVars.length ? { example: { body_text: [bodyVars] } } : {})
                });
            }

            // FOOTER
            if (footerInput?.value.trim()) {
                components.push({ type: "FOOTER", text: footerInput.value.trim() });
            }

            // TEMPLATE TYPE-SPECIFIC HANDLING
            if (templateType === "Catalogue") {
                components.push({
                    type: "BUTTONS",
                    buttons: [{ type: "CATALOG", text: getVal("input[value='View catalog']") || "View catalog" }]
                });
            } else if (templateType === "CallingPermissionRequest") {
                components.push({ type: "CALL_PERMISSION_REQUEST" });
            } else {
                // GENERAL BUTTONS
                const buttons = [];
              
                document.querySelectorAll("#quickReplyContainer .row, #callToActionContainer .border").forEach(btn => {
                    let text = btn.querySelector(".button-text")?.value.trim() || (btn.closest("#CopyCodeContainer") && "Copy offer code");
                    if (!text || buttons.some(b => b.text === text)) return;

                    let button = null;
                    if (btn.closest("#QuickReplayContainer")) button = { type: "QUICK_REPLY", text };
                    else if (btn.closest("#VisitWebsiteContainer")) {
                        const url = btn.querySelector(".website-url")?.value.trim() || "";
                        button = {
                            type: "URL",
                            text,
                            url
                        };

                        // Check for variable and add example
                        if (/{{\s*1\s*}}/.test(url)) {
                            const sample = btn.querySelector("#sampleUrlInput")?.value.trim();
                            if (sample) button.example = [sample];
                        }
                    } else if (btn.closest("#CallPhoneContainer")) button = { type: "PHONE_NUMBER", text, phone_number: btn.querySelector("input[type='tel']")?.value.trim() };
                    else if (btn.closest("#CallWhatsAppContainer")) button = { type: "VOICE_CALL", text };
                    else if (btn.closest("#CompleteFlowContainer")) button = {
                        type: "FLOW", text, flow_id: 1108988787651726,
                        flow_action: "NAVIGATE", navigate_screen: "DETAILS"
                    };
                    else if (btn.closest("#CopyCodeContainer")) {

                        const isLTO = this.cache.templateType?.value === "LimitedTimeOffer";
                        // 🔹 Check for coupon code
                        const couponCode = document.getElementById("couponCodeInput")?.value.trim();
                        if (couponCode && !isLTO) {
                            buttons.push({
                                type: "copy_code",
                                example: couponCode
                            });
                        }
                        else {
                            button = { type: "COPY_CODE", text: "Copy offer code" };
                            const code = btn.querySelector(".offer-code")?.value.trim();
                            if (code) button.example = [code];
                        }                   
                    }

                    if (button) buttons.push(button);
                });

                if (buttons.length) components.push({ type: "BUTTONS", buttons });
            }
        }

        return {
            name: templateName,
            language: language,
            category: category,
            allow_category_change: allowCategoryChange,
            components: components
        };
    },

    saveTemplate() {
        const getVal = (selector) => document.querySelector(selector)?.value || "";
        const templateName = this.cache.TemplateName?.value.trim().toLowerCase().replace(/\s+/g, "_");
        const language = this.cache.languageDropdown?.value || "en_US";
        const category = getVal("input[name='Category']");
        const templateType = getVal("input[name='TemplateType']");
        const bodyText = this.cache.bodyTextarea?.value;
        const allowCategoryChange = this.cache.AllowCategoryChange?.checked ? "true" : "false";
        const templateIdVal = getVal("#WATemplateId") || "0";
        const fileInput = document.querySelector("input[name='mediaFile']");
        const selectedFileName = fileInput?.files[0]?.name || "";
        const existingFileName = document.querySelector("#MediaURL")?.value || "";
        let wabaValue;
        const existingId = getVal("input[type='hidden']#ExistWABABusinessId");
        if (existingId) {
            wabaValue = existingId;
        } else {
            wabaValue = document.querySelector("#WABABusinessId")?.offsetParent
                ? getVal("select#WABABusinessId")
                : getVal("input[type='hidden']#WABABusinessId");
        }
        const formData = new FormData();
        formData.append("WATemplateName", templateName);
        formData.append("LanguageCode", language);
        formData.append("Category", category);
        formData.append("WABABusinessId", wabaValue);
        formData.append("WATemplateId", templateIdVal);
        formData.append("TemplateType", templateType);
        formData.append("WATemplateText", bodyText);
        formData.append("AllowCategoryChange", allowCategoryChange);
        formData.append("MediaURL", selectedFileName || existingFileName);
        formData.append("Component", JSON.stringify(this.buildComponents()));

        fetch('/WAMessage/WATemplate/SaveTemplate', {
            method: 'POST',
            body: formData
        })
            .then(res => res.ok ? res.json() : Promise.reject("HTTP error " + res.status))
            .then(data => {
                console.log("Server Response:", data);
                if (data.success) {
                    showNotification('success', data.message); 
                    window.location.href = '/WAMessage/WATemplate/Index';
                } else {
                    showNotification('danger', data.message);
                }
            })
            .catch(err => {
                showNotification('danger', 'Save failed: ' + err);
            });
    },

    deleteTemplate: function (id) {
        Swal.fire({
            title: 'Are you sure?',
            text: 'Do you want to delete this template?',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#d33',
            cancelButtonColor: '#3085d6',
            confirmButtonText: 'Yes, delete it!',
            cancelButtonText: 'Cancel'
        }).then((result) => {
            if (result.isConfirmed) {
                fetch('/WAMessage/WATemplate/DeleteTemplate', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
                    body: new URLSearchParams({ id, metatemplateId })
                })
                    .then(res => res.json())
                    .then(res => {
                        showNotification(res.success ? 'success' : 'danger', res.message);
                        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                        grid.reload();
                    })
                    .catch(err => {
                        showNotification('danger', 'Delete failed: ' + err);
                    });
            }
        });
    },

    syncTemplate: function (id) {
        Swal.fire({
            title: 'Are you sure?',
            text: 'Do you want to Sync this template?',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#d33',
            cancelButtonColor: '#3085d6',
            confirmButtonText: 'Yes, sync it!',
            cancelButtonText: 'Cancel'
        }).then((result) => {
            if (result.isConfirmed) {
                fetch('/WAMessage/WATemplate/SyncTemplate', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
                    body: new URLSearchParams({ id })
                })
                    .then(res => res.json())
                    .then(res => {
                        showNotification(res.success ? 'success' : 'danger', res.message);
                        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                        grid.reload();
                    })
                    .catch(err => {
                        showNotification('danger', 'Delete failed: ' + err);
                    });
            }
        });
    },
};

function OnDeleteTemplateClicked(id) {
    templateManager.deleteTemplate(id);
}
function OnSyncTemplateClicked(id, metatemplateId) {
    templateManager.syncTemplate(id, metatemplateId);
}
