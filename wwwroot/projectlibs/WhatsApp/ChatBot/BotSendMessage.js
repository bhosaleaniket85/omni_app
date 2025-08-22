
    // Global message counter (for assigning unique IDs)
    let messageCounter = 0;
    let dvBoxId = $('#NodeId').val();


    function getTextEditorHTML(uniqueId, defaultValue = '') {
        return `
    <div class="rich-text-editor-container">
        <div class="text-format-toolbar">
            <span class="editor-btn p-1" data-action="bold" title="Bold">
                <img style="width: 17px;" src="https://img.icons8.com/fluency-systems-filled/48/000000/bold.png" />
            </span>
            <span class="editor-btn p-1" data-action="italic" title="Italic">
                <img style="width: 17px;" src="https://img.icons8.com/fluency-systems-filled/48/000000/italic.png" />
            </span>
            <span class="editor-btn p-1" data-action="strike" title="Strikethrough">
                <img style="width: 17px;" src="https://img.icons8.com/fluency-systems-filled/30/000000/strikethrough.png" />
            </span>
            <span class="editor-btn p-1" data-action="code" title="Monospace">
                <img style="width: 17px;" src="https://img.icons8.com/ios-glyphs/30/000000/code.png" />
            </span>
            <div class="emoji-container" style="position: relative; display: inline-block;">
                <span class="editor-btn p-1" id="emojiButton_${uniqueId}" title="Insert emoji">
                    <img style="width: 17px;" src="https://img.icons8.com/fluency-systems-filled/48/000000/happy.png" />
                </span>
                <emoji-picker id="emojiPicker_${uniqueId}" style="display:none; position: absolute;z-index: 1000;"></emoji-picker>
            </div>
        </div>
        <textarea class="form-control rich-text-area" id="txtTextMessage_${uniqueId}" placeholder="Enter text message">${defaultValue}</textarea>
        <span class="form-text">Please enter the TextMessage.</span>
    </div>`;
    }

    function initTextEditorForField(uniqueId) {
        const textarea = document.getElementById(uniqueId);
    if (!textarea) return;

    // Get the toolbar elements
    const toolbar = textarea.parentNode.querySelector('.text-format-toolbar');
    const emojiButton = document.getElementById(`emojiButton_${uniqueId}`);
    const emojiPicker = document.getElementById(`emojiPicker_${uniqueId}`);


    // Function to wrap selected text in textarea
    function wrapText(prefix, suffix) {
            const startPos = textarea.selectionStart;
    const endPos = textarea.selectionEnd;
    const selectedText = textarea.value.substring(startPos, endPos);
    const isEmpty = !selectedText;

    // Insert formatted text
    textarea.value = textarea.value.substring(0, startPos) +
    (isEmpty ? prefix + suffix : prefix + selectedText + suffix) +
    textarea.value.substring(endPos);

    // Set cursor position
    if (isEmpty) {
        textarea.selectionStart = textarea.selectionEnd = startPos + prefix.length;
            } else {
        textarea.selectionStart = startPos;
    textarea.selectionEnd = startPos + prefix.length + selectedText.length + suffix.length;
            }
    textarea.focus();
        }

        // Toolbar actions
        toolbar.addEventListener('click', (e) => {
            const btn = e.target.closest('.editor-btn');
    if (!btn) return;
    e.preventDefault();

    const action = btn.dataset.action;
    if (action === 'bold') wrapText('*', '*');
    if (action === 'italic') wrapText('_', '_');
    if (action === 'strike') wrapText('~', '~');
    if (action === 'code') wrapText('`', '`');

    textarea.focus();
        });

        // Emoji picker logic
           emojiButton.addEventListener('click', (ev) => {
        ev.stopPropagation();

    // Toggle only this emoji picker (not all)
    if (emojiPicker.style.display === 'none' || !emojiPicker.style.display) {
        emojiPicker.style.display = 'block';
        } else {
        emojiPicker.style.display = 'none';
        }

    emojiPicker.style.left = '-82px';
    });


        emojiPicker.addEventListener('emoji-click', (event) => {
            const emojiChar = event.detail.unicode;
    if (!emojiChar) return;

    const startPos = textarea.selectionStart;
    const endPos = textarea.selectionEnd;

    textarea.value = textarea.value.substring(0, startPos) +
    emojiChar +
    textarea.value.substring(endPos);

    textarea.selectionStart = textarea.selectionEnd = startPos + emojiChar.length;
    textarea.focus();
    emojiPicker.style.display = 'none';
        });

        // Hide emoji picker on outside click
        document.addEventListener('click', (e) => {
            if (!emojiButton.contains(e.target) && !emojiPicker.contains(e.target)) {
        emojiPicker.style.display = 'none';
            }
        });

        window.addEventListener('resize', () => emojiPicker.style.display = 'none');
        window.addEventListener('scroll', () => emojiPicker.style.display = 'none');
    }

    function LoadVariables() {
        debugger;
    var url = "/WAMessage/WAChatBotFlowBuilder/GetVariableList";
    var botId = getUrlVars()["id"]?.replace('#', '').trim();

    if (!botId || isNaN(botId)) {
        console.error("Invalid Bot ID");
    return;
        }

    // Show loading state for all dropdowns
    $(".custom-variables").html('<option value="" disabled selected>Loading...</option>');

    $.ajax({
        type: "POST",
    url: url,
    data: JSON.stringify({flowChatBotId: parseInt(botId) }),
    contentType: "application/json",
    dataType: "json",
    success: function(response) {
        console.group("Variable List Response");

    // 1. Verify response structure
    if (!response || !response.success || !response.data) {
        console.error("Invalid response format", response);
    $(".custom-variables").html('<option value="">Error loading data</option>');
    console.groupEnd();
    return;
                }

    // 2. Log received data
    console.log("Received variables:", response.data);

    // 3. Populate ALL dropdowns
    $(".custom-variables").each(function() {
                    var $dropdown = $(this);
    $dropdown.empty().append('<option value="">Select Variable</option>');

    if (Array.isArray(response.data)) {
        response.data.forEach(function (item) {
            var vals = item.value;
            var texts = item.text;
            if (vals && texts) {
                $dropdown.append(
                    $('<option>').val(item.value).text(item.text)
                );
            }
        });
    console.log("Successfully populated dropdown:", $dropdown.attr('id'));
                    } else {
        console.error("Response data is not an array");
    $dropdown.append('<option value="">Invalid data format</option>');
                    }
                });

    console.groupEnd();
            },
    error: function(xhr, status, error) {
        console.error("AJAX Error:", {
            Status: status,
            Error: error,
            Response: xhr.responseText,
            StatusCode: xhr.status
        });
    $(".custom-variables").html('<option value="">Load Error - check console</option>');
    console.groupEnd();
            }
        });
    }

    function getUniqueIdForSendSms() {
        return '_' + Math.random().toString(36).substr(2, 15);
    }

    function addNewSendMessageReply(type) {
        messageCounter++;
    const li = document.createElement('li');
    var className = type == "Image" ? "liSendMessageImage" : type == "Document" ? "liSendMessageDocument" :
    type == "Audio" ? "liSendMessageAudio" : type == "Video" ? "liSendMessageVideo" : "liSendMessage";
    li.className = className;
    var uniqueId = getUniqueIdForSendSms();
    li.setAttribute('data-id', uniqueId);

    let html = `<button type="button" class="btnRemoveNode" onclick="removeSendMessageReply(event, '${uniqueId}')">&times;</button>`;

    if (type === "Text") {
        html += `<div class="padding-bottom">
                ${getTextEditorHTML(uniqueId)}
            </div>`;
            setTimeout(() => initTextInputFormatting(uniqueId), 0);
        }
    else if (type === "Image") {
        html += `<div class="padding-bottom">
                <img id="imgSourceFile_${uniqueId}" src="/images/uploadimagesample.jpeg" alt="Image Preview" height="50" width="50" />
                <div class="input_container">
                    <input type="file" id="imgSource_${uniqueId}" accept="image/*" onchange="handleFileChange(event, 'image', '${uniqueId}')" />
                </div>
                <div class="form-text">Please select Image.</div>
               <select id="ddlVariables_${uniqueId}" class="custom-select custom-variables" onchange="SetVariableToControl(this)">
                </select>
                ${getTextEditorHTML(uniqueId)}
            </div>`;
            setTimeout(() => initTextInputFormatting(uniqueId), 0);
        }
    else if (type === "Document") {
        html += `<div class="padding-bottom">
                <iframe id="docPreview_${uniqueId}" width="100%" height="100"></iframe>
                <div class="input_container">
                    <input type="file" id="docSource_${uniqueId}" accept="application/pdf" onchange="handleFileChange(event, 'document', '${uniqueId}')" />
                </div>
                <div class="form-text">Please select Document.</div>
                <div>
                    <textarea class="form-control" id="txtSourceLink_${uniqueId}" placeholder="Enter text message"></textarea>
                    <div class="form-text">Please select link variable or enter link.</div>
                </div>
              <select id="ddlVariables_${uniqueId}" class="custom-select custom-variables" onchange="SetVariableToControl(this)">
                </select>
                ${getTextEditorHTML(uniqueId)}
            </div>`;
            setTimeout(() => initTextInputFormatting(uniqueId), 0);
        }
    else if (type === "Audio") {
        html += `<div>
                <audio id="audioPreview_${uniqueId}" controls style="width: 100%;"></audio>
                <div class="input_container">
                    <input type="file" id="audioSource_${uniqueId}" accept="audio/*" onchange="handleFileChange(event, 'audio', '${uniqueId}')" />
                </div>
                <div class="form-text">Please select Audio.</div>
            </div>`;
        }
    else if (type === "Video") {
        html += `<div class="padding-bottom">
                <video id="videoPreview_${uniqueId}" controls style="width: 100%; height: auto;"></video>
                <div class="input_container">
                    <input type="file" id="videoSource_${uniqueId}" accept="video/*" onchange="handleFileChange(event, 'video', '${uniqueId}')" />
                </div>
                <div class="form-text">Please select Video.</div>
                <select id="ddlVariables_${uniqueId}" class="custom-select custom-variables" onchange="SetVariableToControl(this)">
                </select>
                ${getTextEditorHTML(uniqueId)}
            </div>`;
            setTimeout(() => initTextInputFormatting(uniqueId), 0);
        }

    li.innerHTML = html;
    document.getElementById('sendMessageList').appendChild(li);
    setTimeout(LoadVariables, 50); // Small delay to ensure DOM is ready
    }

    function removeSendMessageReply(event, id) {
        event.preventDefault();
    const li = document.querySelector('li[data-id="' + id + '"]');
    if (li) {
        li.parentNode.removeChild(li);
        }
    }

    function handleFileChange(event, fileType, id) {
        const file = event.target.files[0];
    if (!file) return;
    const maxFileSize = 5 * 1024 * 1024; // 5MB
        if (file.size > maxFileSize) {
        alert("File size exceeds the allowed limit of 5MB.");
    return;
        }
    const blobUrl = URL.createObjectURL(file);
    if (fileType === 'image') {
        document.getElementById('imgSourceFile_' + id).src = blobUrl;
        } else if (fileType === 'document') {
        document.getElementById('docPreview_' + id).src = blobUrl;
        } else if (fileType === 'audio') {
            const audioElem = document.getElementById('audioPreview_' + id);
    audioElem.src = blobUrl;
    audioElem.load();
        } else if (fileType === 'video') {
            const videoElem = document.getElementById('videoPreview_' + id);
    videoElem.src = blobUrl;
    videoElem.load();
        }
    }

    function SetVariableToControl(elm) {
                     debugger;
    // 1. Find the closest message container
    const messageItem = elm.closest('li[data-id]');
    if (!messageItem) {
        console.error("Could not find message item container");
    return;
        }

    // 2. Get the unique ID of this message item
    const uniqueId = messageItem.getAttribute('data-id');
    console.log("Working with message item ID:", uniqueId);

    // 3. Get the selected variable
    const selectedOption = elm.options[elm.selectedIndex];
    if (!selectedOption || !selectedOption.text) {
        console.error("No valid variable selected");
    return;
        }
    const variable = selectedOption.text.trim();
    const textToInsert = `{{ ${variable}}}`;
    console.log("Inserting variable:", textToInsert);

    // 4. Find the textarea to insert into - prioritize focused element
    let targetTextarea = document.activeElement;

    // Check if active element is a textarea in this message item
    if (!targetTextarea || targetTextarea.tagName !== 'TEXTAREA' ||
    !targetTextarea.closest('li[data-id]') === messageItem) {
        // Default to the main message textarea
        targetTextarea = messageItem.querySelector(`#txtTextMessage_${uniqueId}`);
    console.log("Defaulting to main textarea:", targetTextarea);
        }

    // 5. Insert the variable into the textarea
    if (targetTextarea && targetTextarea.tagName === 'TEXTAREA') {
        console.log("Found target textarea:", targetTextarea.id);

    const startPos = targetTextarea.selectionStart;
    const endPos = targetTextarea.selectionEnd;

    // Insert the variable at cursor position
    targetTextarea.value = targetTextarea.value.substring(0, startPos) +
    textToInsert +
    targetTextarea.value.substring(endPos);

    // Update cursor position
    targetTextarea.selectionStart = targetTextarea.selectionEnd = startPos + textToInsert.length;
    targetTextarea.focus();

    console.log("Successfully inserted variable into:", targetTextarea.id);
        } else {
        console.error("Could not find a valid textarea to insert into");
        }

    // 6. Reset the dropdown
    elm.value = "";
    console.log("Dropdown reset complete");
    }
    function populateSendMessageList(messageData) {
        debugger;
    messageData.forEach(function (msg) {
            var uniqueId = msg.Id;
    const li = document.createElement('li');
    var className = msg.Type == "Image" ? "liSendMessageImage" : msg.Type == "Document" ? "liSendMessageDocument" :
    msg.Type == "Audio" ? "liSendMessageAudio" : msg.Type == "Video" ? "liSendMessageVideo" : "liSendMessage";
    li.className = className;
    li.setAttribute('data-id', uniqueId);

    let html = `<button type="button" class="btnRemoveNode" onclick="removeSendMessageReply(event, '${uniqueId}')">&times;</button>`;

    if (msg.Type === "text") {
        html += `<div class="padding-bottom">
                    ${getTextEditorHTML(uniqueId, msg.MessageText)}
                </div>`;
                setTimeout(() => initTextInputFormatting(uniqueId), 0);
            }
    else if (msg.Type === "image") {
        html += `<div class="padding-bottom">
                    <img id="imgSourceFile_${uniqueId}" src="${msg.Link || '/images/uploadimagesample.jpeg'}" alt="Image Preview" height="50" width="50" />
                    <div class="input_container">
                        <input type="file" id="imgSource_${uniqueId}" accept="image/*" onchange="handleFileChange(event, 'image', '${uniqueId}')" />
                    </div>
                    <div class="form-text">Please select Image.</div>
                   <select id="ddlVariables_${uniqueId}" class="custom-select custom-variables" onchange="SetVariableToControl(this)">
                    </select>
                    ${getTextEditorHTML(uniqueId, msg.MessageText)}
                </div>`;
                setTimeout(() => initTextInputFormatting(uniqueId), 0);
            }
    else if (msg.Type === "document") {
        html += `<div class="padding-bottom">
                    <iframe id="docPreview_${uniqueId}" width="100%" height="100" src="${msg.Link || ''}"></iframe>
                    <div class="input_container">
                        <input type="file" id="docSource_${uniqueId}" accept="application/pdf" onchange="handleFileChange(event, 'document', '${uniqueId}')" />
                    </div>
                    <div class="form-text">Please select Document.</div>
                   <select id="ddlVariables_${uniqueId}" class="custom-select custom-variables" onchange="SetVariableToControl(this)">
                    </select>
                    <div>
                        <textarea class="form-control" id="txtSourceLink_${uniqueId}" placeholder="Enter text message">${msg.LinkUrlText || ""}</textarea>
                        <div class="form-text">Please select link variable or enter link.</div>
                    </div>
                    ${getTextEditorHTML(uniqueId, msg.MessageText)}
                </div>`;
                setTimeout(() => initTextInputFormatting(uniqueId), 0);
            }
    else if (msg.Type === "audio") {
        html += `<div class="padding-bottom">
                    <audio id="audioPreview_${uniqueId}" controls style="width: 100%;" src="${msg.Link || ''}"></audio>
                    <div class="input_container">
                        <input type="file" id="audioSource_${uniqueId}" accept="audio/*" onchange="handleFileChange(event, 'audio', '${uniqueId}')" />
                    </div>
                    <div class="form-text">Please select Audio.</div>
                </div>`;
            }
    else if (msg.Type === "video") {
        html += `<div class="padding-bottom">
                    <video id="videoPreview_${uniqueId}" controls style="width: 100%; height: auto;" src="${msg.Link || ''}"></video>
                    <div class="input_container">
                        <input type="file" id="videoSource_${uniqueId}" accept="video/*" onchange="handleFileChange(event, 'video', '${uniqueId}')" />
                    </div>
                    <div class="form-text">Please select Video.</div>
                  <select id="ddlVariables_${uniqueId}" class="custom-select custom-variables" onchange="SetVariableToControl(this)">
                    </select>
                    ${getTextEditorHTML(uniqueId, msg.MessageText)}
                </div>`;
                setTimeout(() => initTextInputFormatting(uniqueId), 0);
            }

    LoadVariables();
    li.innerHTML = html;
    document.getElementById('sendMessageList').appendChild(li);
        });
    }



    function saveSendMessageNode() {
            debugger;
    const form = document.getElementById('frmSendMessageBot');
    const formData = new FormData(form);

    const messageList = [];
    const items = document.querySelectorAll('#sendMessageList li');

    items.forEach(function (li) {
            const id = li.getAttribute('data-id');
    let type = "text";
    let file = null;
    let sourceLinkText = '';
    let textMessage = '';

    // Check for text message
    const textInput = document.getElementById('txtTextMessage_' + id);
    if (textInput) {
        textMessage = textInput.value;
            }

    // Check for source link (for documents)
    const linkInput = document.getElementById('txtSourceLink_' + id);
    if (linkInput) {
        sourceLinkText = linkInput.value;
            }

    // Detect media type and get file
    const imgInput = document.getElementById('imgSource_' + id);
    const docInput = document.getElementById('docSource_' + id);
    const audioInput = document.getElementById('audioSource_' + id);
    const videoInput = document.getElementById('videoSource_' + id);

    if (imgInput && imgInput.files && imgInput.files[0]) {
        type = "image";
    file = imgInput.files[0];
            }
    else if (docInput && docInput.files && docInput.files[0]) {
        type = "document";
    file = docInput.files[0];
            }
    else if (audioInput && audioInput.files && audioInput.files[0]) {
        type = "audio";
    file = audioInput.files[0];
            }
    else if (videoInput && videoInput.files && videoInput.files[0]) {
        type = "video";
    file = videoInput.files[0];
            }

    // Validate that either text or file is present
    if (!textMessage && !file) {
        Swal.fire('Error', `Message ${id} must have either text or a file`, 'error');
    throw new Error(`Message ${id} must have either text or a file`);
            }

    messageList.push({
        Id: id,
    Type: type,
    MessageText: textMessage,
    Link: '',
    IsFilePresent: file !== null,
    FileName: file ? file.name : '',
    LinkUrlText: sourceLinkText
            });

    if (file) {
        formData.append("file_" + id, file);
            }
        });

    var flowChatBotId = getUrlVars()["id"].replace('#', '');
    var FromNodeId = $('#FromNodeId').val();
    var ToNodeId = $('#ToNodeId').val();
    var FromOptionId = $('#FromOptionId').val();
    var ToOptionId = $('#ToOptionId').val();
    var messageListJson = JSON.stringify(messageList);
    var ParentNodeId = $('#parentId_' + dvBoxId).val();

    formData.append("NodeId", dvBoxId);
    formData.append("BotTitle", $('#BotTitle').val());
    formData.append("FlowType", $('#FlowType').val());
    formData.append("WAFlowChatBotId", Number(flowChatBotId));
    formData.delete("BotSendMessageData");
    formData.append("BotSendMessageData", messageListJson);
    formData.append("ParentNodeId", ParentNodeId);
    formData.append("FromNodeId", FromNodeId);
    formData.append("ToNodeId", ToNodeId);
    formData.append("FromOptionId", FromOptionId);
    formData.append("ToOptionId", ToOptionId);

    $.ajax({
        url: '@Url.Action("SaveSendMessageNodeData", "WAChatBotFlowBuilder")',
    type: 'POST',
    data: formData,
    processData: false,
    contentType: false,
    success: function (response) {
                if (response.status) {
                    var dataList = JSON.parse(response.data);
    var _dvBoxItems = document.getElementById('dvBoxItems_' + dvBoxId);
    _dvBoxItems.innerHTML = "";
    const h3 = document.createElement('span');
    h3.innerHTML = "Title : " + $('#BotTitle').val();
    _dvBoxItems.appendChild(h3);

                    dataList.forEach((item) => {
                        var className = item.Type === "image" ? "liSendMessageImage" :
    item.Type === "document" ? "liSendMessageDocument" :
    item.Type === "audio" ? "liSendMessageAudio" :
    item.Type === "video" ? "liSendMessageVideo" : "liSendMessage";
    const content = document.createElement('div');
    content.classList.add(className);
    var attachLink = item.Link;

    if (item.Type === "image") {
        content.innerHTML = "<img style='height: 100px;' src='" + item.Link + "' /><br>";
                        }
    else if (item.Type === "document") {
        content.innerHTML = `<iframe width='100%' height='100%' src='` + item.Link + `'></iframe>`;
                        }
    else if (item.Type === "audio") {
        content.innerHTML = `<audio controls style="width: 100%;" src="${item.Link || ''}"></audio>`;
                        }
    else if (item.Type === "video") {
        content.innerHTML = `<video controls style="width: 100%; height: auto;" src="${item.Link || ''}"></video>`;
                        }
    if (item.MessageText) {
        content.innerHTML += '<span>' + item.MessageText + '</span>';
                        }
    _dvBoxItems.appendChild(content);
                    });

    editor.drawflow.drawflow.Home.data[dvBoxId].html = '<div id="dvSendMessageBox_' + dvBoxId + '">' + document.getElementById('dvSendMessageBox_' + dvBoxId).innerHTML + '</div>';
    flowChat.UpdateFlowData();
    updateConnectionNodeLine();

    Swal.fire({title: 'Success', text: response.Message, icon: 'success' });
                } else {
        Swal.fire({ title: 'Error', text: response.Message, icon: 'error' });
                }
            },
    error: function (xhr, status, error) {
        Swal.fire({ title: 'Error', text: 'An error occurred while saving: ' + error, icon: 'error' });
            }
        });
    }
    function updateConnectionNodeLine() {
        try {
        editor.updateConnectionNodes('node-' + dvBoxId);
        } catch (e) {
    }
    }
    function getUrlVars() {
        var vars = { };
    var parts = window.location.href.replace(/[?&]+([^=&]+)=([^&]*)/gi, function(m,key,value) {
        vars[key] = value;
        });
    return vars;
    }
    // On edit, load existing data via AJAX and populate the form
    window.onload = function () {
        // Example: Replace '/YourController/GetMessageData' with your actual URL and add any required parameters
        fetch('/YourController/GetMessageData?id=123')
            .then(response => response.json())
            .then(data => {
                // data is expected to be an array of message objects
                populateSendMessageList(data);
                // Optionally fill other form fields here (like BotTitle, etc.)
            })
            .catch(error => console.error('Error loading edit data:', error));
    };
    function initTextInputFormatting(uniqueId) {
        initTextEditorForField(`txtTextMessage_${uniqueId}`);
    }

    // Initialize event listeners
    $(document).ready(function() {
        // Attach event listeners for adding new nodes
        $('#btnSendText').click(function () {
            addNewSendMessageReply("Text");
        });

    $('#btnSendImage').click(function() {
        addNewSendMessageReply("Image");
        });

    $('#btnSendDoc').click(function() {
        addNewSendMessageReply("Document");
        });

    $('#btnSendAudio').click(function() {
        addNewSendMessageReply("Audio");
        });

    $('#btnSendVideo').click(function() {
        addNewSendMessageReply("Video");
        });

    $('#btnSave').click(function(event) {
            // Check if any media is selected
            const items = document.querySelectorAll('#sendMessageList li');

    if (items.length === 0) {
        let backdrop = document.createElement("div");
    backdrop.id = "customBackdrop";
    backdrop.style.position = "fixed";
    backdrop.style.top = "0";
    backdrop.style.left = "0";
    backdrop.style.width = "100vw";
    backdrop.style.height = "100vh";
    backdrop.style.background = "rgba(0, 0, 0, 0.5)";
    backdrop.style.zIndex = "1050";
    document.body.appendChild(backdrop);

    Swal.fire({
        title: 'Error',
    text: 'Please select at least one media or button before saving.',
    icon: 'error'
                }).then(() => {
        document.getElementById("customBackdrop")?.remove();
                });

    event.stopPropagation();
    return;
            }
    saveSendMessageNode();
        });

    // Initialize for static textareas
    initTextEditorForField("BotTitle");


    });
    $(document).on('shown.bs.offcanvas', '#offCanEventAction', function () {
        // Set BotTitle from hidden field
        var botTitleValue = $('#BotTitleHidden').val();
    if (botTitleValue) {
        $('#BotTitle').val(botTitleValue);
        }

    // Load message nodes
    var _sendMessageData = $('#BotSendMessageData').val();
    if (_sendMessageData && _sendMessageData.trim() !== "") {
            try {
                var dataList = JSON.parse(_sendMessageData);
                // Convert type to lowercase to match save logic
                dataList.forEach(d => d.Type = d.Type.toLowerCase());
    populateSendMessageList(dataList);
    updateConnectionNodeLine();
            } catch (e) {
        console.error("Error parsing message data:", e);
            }
        }
    });


