
         const MAX_SECTIONS = 10;
         const MAX_ROWS = 10;
         let sectionCount = 0;
           let totalRowCount = 0;
         const _nodeId = $('#NodeId').val();
         debugger;
             const _MultiListData = $('#MultiListData').val();
             const _DynamicListBtnId = $('#DynamicListBtnId').val();
             function toggleSectionsVisibility() {
                 var isChecked = document.getElementById('chkDynamicList').checked;
                 document.getElementById('dvDynamicList').style.display = isChecked ? 'block' : 'none';
                 document.getElementById('sectionsContainer').style.display = isChecked ? 'none' : 'block';
                 document.getElementById('btnAddSection').style.display = isChecked ? 'none' : 'inline-block';
             }
             window.addEventListener('DOMContentLoaded', toggleSectionsVisibility);
         
                 function LoadVariables() {
            debugger;
            var url = "/WAMessage/WAChatBotFlowBuilder/GetVariableList";
            var botId = getUrlVars()["id"]?.replace('#', '').trim();

            // 1. Try multiple sources for botId
            var botId = $('#FlowChatBotId').val() || // First check hidden field
                       getUrlParameter('id') || // Then check URL
                       (typeof Model !== 'undefined' && Model.WAFlowChatBotId ? Model.WAFlowChatBotId.toString() : null); // Then check Model

            console.log("Attempting to load variables with botId:", botId);

            if (!botId || isNaN(botId)) {
                console.log("Bot ID not available - this might be a new creation");
                $("#ddlVeriables").html('<option value="0" selected>Variables will load after saving</option>');
                return;
            }

            // Show loading state
            $("#ddlVeriables").html('<option value="0" disabled selected>Loading variables...</option>');

            $.ajax({
                type: "POST",
                url: url,
                data: JSON.stringify({ flowChatBotId: parseInt(botId) }),
                contentType: "application/json",
                dataType: "json",
                success: function(response) {
                    console.group("Variable List Response");

                    // 1. Verify response matches backend structure
                    if (!response || !response.success || !response.data) {
                        console.error("Invalid response format", response);
                        $("#ddlVeriables").html('<option value="0">Error loading variables</option>');
                        console.groupEnd();
                        return;
                    }

                    // 2. Log received data
                    console.log("Received variables:", response.data);

                    // 3. Populate dropdown
                    var $dropdown = $("#ddlVeriables");
                    $dropdown.empty().append('<option value="0">Select Variable</option>');

                    if (Array.isArray(response.data)) {
                        response.data.forEach(function(item) {
                            // Match backend SelectListItem structure
                            var value = item.value || item.Value;
                            var text = item.text || item.Text;

                            if (value !== undefined && text !== undefined) {
                                $dropdown.append(
                                    $('<option>').val(value).text(text)
                                );
                            }
                        });
                        console.log("Successfully populated dropdown");
                    } else {
                        console.error("Response data is not an array");
                        $dropdown.append('<option value="0">Invalid data format</option>');
                    }

                    console.groupEnd();
                },
                error: function(xhr, status, error) {
                    console.error("AJAX Error:", {
                        Status: status,
                        Error: error,
                        Response: xhr.responseText,
                        StatusCode: xhr.status
                    });
                    $("#ddlVeriables").html('<option value="0">Error loading variables</option>');
                }
            });
        }

        // Helper function to get URL parameters
        function getUrlParameter(name) {
            name = name.replace(/[\[\]]/g, '\\$&');
            var regex = new RegExp('[?&]' + name + '(=([^&#]*)|&|#|$)');
            var results = regex.exec(window.location.href);
            if (!results) return null;
            if (!results[2]) return '';
            return decodeURIComponent(results[2].replace(/\+/g, ' '));
        }
                $(document).ready(function () {
           
            LoadVariables();
            LoadData();
        });

       
         
        function SetVariableToControl(variable) {
           
            if (variable != "Variable") {
                var curPos = document.getElementById("body").selectionStart;
                var text_to_insert = ("{{" + variable + "}}");
                // setting the updated value in the text area
                var txtTextMessage = $("#body");
                // will get the value of the text area
                let x = txtTextMessage.val();
                txtTextMessage.val(x.slice(0, curPos) + text_to_insert + x.slice(curPos));
            }
            $("#ddlVeriables").prop("selectedIndex", 0);


        }
            

           // Add Section
             function addSection() {
                 debugger;
                    if (sectionCount >= MAX_SECTIONS) {
            Swal.fire({ title: 'Limit Reached', html: `Maximum ${MAX_SECTIONS} sections allowed` });
            return;
        }
                 sectionCount++;
                 const sectionsContainer = document.getElementById('sectionsContainer');
                 const uniqueId = getUniqueId();
                 const sectionDiv = document.createElement('div');
                 sectionDiv.className = 'section';
                 sectionDiv.id = `section-${sectionCount}`;
                 sectionDiv.innerHTML = `
                                                                                     <label>Section ${sectionCount} Title:</label>
                                                                                     <input type="hidden"  class="form-control"  id="hfsectionId-${sectionCount}" name="hfsectionId-${sectionCount}" value="${uniqueId}" />
                                                                                     <input type="text" maxlength="24"  class="form-control sectionTitle" name="sectionTitle-${sectionCount}" placeholder="Enter section title" required /> <span class="text-sm">max 24 charectors allowed</span>
                                                                                     <div id="rows-container-${sectionCount}"></div>
                                                                                     <button type="button" title="Add New Row" onclick="addRow(${sectionCount})"><i class="fa fa-plus" aria-hidden="true"></i></button>
                                                                                     <button type="button" onclick="removeSection(${sectionCount})" style="background-color:#dc3545;"><i class="fa fa-trash" aria-hidden="true"></i></button>
                                                                                 `;
                 sectionsContainer.appendChild(sectionDiv);
             }

             // Remove Section
             function removeSection(sectionId) {
                 if (confirm('Are you sure to delete this Option?')) {
                     editor.removeNodeOutput(_nodeId, "output_" + sectionId);
                     const hfsectionId = document.getElementById(`hfsectionId-${sectionId}`);
                     const sectionDiv = document.getElementById(`section-${sectionId}`);
                     if (sectionDiv) {
                         sectionDiv.remove();
                         sectionCount--;
                     }
                     const sectionDiv1 = document.getElementById(`btnMLOption${hfsectionId.value}`);
                     if (sectionDiv1) {
                         sectionDiv1.remove();
                     }
                     try {
                         editor.updateConnectionNodes('node-' + _nodeId);
                     } catch (e) {

                     }
                 }
             }

            // Add Row
             function addRow(sectionId) {
                 debugger;
                          if (totalRowCount >= MAX_ROWS) {
            Swal.fire({ title: 'Limit Reached', html: `Maximum ${MAX_ROWS} total rows allowed` });
            return;
        }

                    totalRowCount++; // Increment global total row count

                 const uniqueId = getUniqueId();
                 const rowsContainer = document.getElementById(`rows-container-${sectionId}`);
                 const rowDiv = document.createElement('div');
                 rowDiv.className = 'row';
                 rowDiv.innerHTML = `
                                                                                     <input type="hidden"  class="form-control" name="rowId-${sectionId}" value="${uniqueId}" />
                                                                                     <input type="text" maxlength="24" class="form-control" name="rowTitle-${sectionId}" placeholder="Enter Row Title" required /><span class="text-sm">max 24 charectors allowed</span>
                                                                                     <input type="text" maxlength="72" class="form-control" name="rowDescription-${sectionId}" placeholder="Enter Description" required /><span class="text-sm">max 72 charectors allowed</span>
                                                                                     <button type="button" onclick="removeRow(this)"><i class="fa fa-trash" aria-hidden="true"></i></button>
                                                                                 `;
                 rowsContainer.appendChild(rowDiv);
             }

             // Remove Row
             function removeRow(button) {
                 const rowDiv = button.parentElement;
                 if (rowDiv) {
                     rowDiv.remove();
                 }
             }

             function getUniqueId() {
                 return Math.random().toString(36).substr(2, 15);
             };

          
                    // Submit Form with AJAX
        function submitForm() {
            debugger;

            const header = document.getElementById('header').value;
            const body = document.getElementById('body').value;
            const footer = document.getElementById('footer').value;
            const buttonLabel = document.getElementById('buttonLabel').value;
            const BotTitle = document.getElementById('BotTitle').value;
            const NodeId = $('#NodeId').val();
            var waflowChatBotId = getUrlVars()["id"].replace('#', '');

            var FlowType = $('#FlowType').val();
            var FromNodeId = $('#FromNodeId').val();
            var ToNodeId = $('#ToNodeId').val();
            var FromOptionId = $('#FromOptionId').val();
            var ToOptionId = $('#ToOptionId').val();
            var VariableName = $('#VariableName').val();
            var VariableValidationType = $('#ddlVariableValidationType').val();
            var VariableErrorMessage = $('#VariableErrorMessage').val();
            var IsDynamicListEnabled = document.getElementById('chkDynamicList').checked;
            var FetchFromVariable = $('#txtFetchFromVariable').val();
            var DynamicItemFilter = $('#txtDynamicItemFilter').val();

            var DynamicListBtnId = $('#DynamicListBtnId').val();
            if (!DynamicListBtnId) {
                DynamicListBtnId = Math.random().toString(36).substring(2, 10);
            }

            if (!header) {
                Swal.fire({ title: 'Header is blank', html: 'Header cannot be blank...' });
                return false;
            }
            if (!body) {
                Swal.fire({ title: 'Body is blank', html: 'Body cannot be blank...' });
                return false;
            }
            if (!buttonLabel) {
                Swal.fire({ title: 'Button label is blank', html: 'Button label cannot be blank...' });
                return false;
            }

            let rowCounts = 0;
            const Sections = [];

            if (!IsDynamicListEnabled) {
                if (sectionCount <= 0) {
                    Swal.fire({ title: 'Section is blank', html: 'At least one section required...' });
                    return false;
                }

                $(".section").each(function () {
                    var i = this.id.split('-')[1];
                    const sectionElement = document.getElementById(`section-${i}`);
                    if (sectionElement) {
                        const id = sectionElement.querySelector(`#hfsectionId-${i}`).value;
                        const sectionTitle = sectionElement.querySelector(`input[name="sectionTitle-${i}"]`).value;
                        const Rows = [];

                        sectionElement.querySelectorAll('.row').forEach((rowElement, rowIndex) => {
                            rowCounts++;
                            const rowId = rowElement.querySelector('input[name^="rowId-"]').value;
                            const rowTitle = rowElement.querySelector('input[name^="rowTitle-"]').value;
                            const rowDescription = rowElement.querySelector('input[name^="rowDescription-"]').value;
                            const outputId = `output_${id}_${rowId}`;

                            Rows.push({
                                Id: rowId,
                                Title: rowTitle,
                                Description: rowDescription,
                                OutputId: outputId,
                                IsFirstOfSection: rowIndex === 0
                            });
                        });

                        Sections.push({
                            Id: id,
                            SectionTitle: sectionTitle,
                            Rows: Rows
                        });
                    }
                });

                if (rowCounts <= 0) {
                    Swal.fire({ title: 'Section row is blank', html: 'At least one row required...' });
                    return false;
                }
            }

            const data = {
                BotTitle: BotTitle,
                Header: header,
                Body: body,
                Footer: footer,
                ButtonLabel: buttonLabel,
                Sections: Sections,                 // ✅ PascalCase
                WAFlowChatBotId: waflowChatBotId,   // ✅ PascalCase
                NodeId: NodeId,
                FlowType: FlowType,
                FromNodeId: FromNodeId,
                ToNodeId: ToNodeId,
                FromOptionId: FromOptionId,
                ToOptionId: ToOptionId,
                ParentNodeId: $('#ParentNodeId').val(),
                VariableName: VariableName,
                VariableValidationType: VariableValidationType,
                VariableErrorMessage: VariableErrorMessage,
                FetchFromVariable: FetchFromVariable,
                DynamicItemFilter: DynamicItemFilter,
                IsDynamicListEnabled: IsDynamicListEnabled,
                DynamicListBtnId: DynamicListBtnId
            };

            try {
                $.ajax({
                    url: '/WAMessage/WAChatBotFlowBuilder/SaveMultiListData',
                    type: 'POST',
                    contentType: 'application/json',
                    data: JSON.stringify(data),
                    success: function (result) {
                        var _data = result.data;
                        Swal.fire({ title: 'Multi Data', html: "Multilist updated successfully." });

                        // ✅ Update UI...
                        var _dvBoxItems = document.getElementById('dvBoxMultiList_' + _nodeId);
                        _dvBoxItems.innerHTML = "";
                        const h3 = document.createElement('span');
                        h3.innerHTML = "Title : " + $('#BotTitle').val();
                        _dvBoxItems.appendChild(h3);

                        const content = document.createElement('div');
                        content.classList.add('boxContent');

                        if (header)
                            content.innerHTML += '<boxheader>' + header + '</boxheader>';
                        if (body)
                            content.innerHTML += '<span>' + body + '</span>';
                        if (footer)
                            content.innerHTML += '<botfooter>' + footer + '</botfooter>';
                        _dvBoxItems.appendChild(content);

                        var dvBoxQuetionOptionsButton = document.getElementById('dvBoxMultiListButton_' + _nodeId);
                        dvBoxQuetionOptionsButton.innerHTML = '';
                        var index = 0;

                        if (!_data.isDynamicListEnabled) {
                            _data.sections.forEach((section, sectionIndex) => {
                                const labelDiv = document.createElement('div');
                                labelDiv.classList.add('wati-section-label');
                                labelDiv.textContent = section.sectionTitle;
                                dvBoxQuetionOptionsButton.appendChild(labelDiv);

                                const sectionContainer = document.createElement('div');
                                sectionContainer.classList.add('wati-section-container');

                                section.rows.forEach((row, rowIndex) => {
                                    const controlId = 'btnAQBOption_' + section.id + '_' + row.id;
                                    let existingBtn = document.getElementById(controlId);

                                    if (!existingBtn) {
                                        const rowHtml = `<div class="btn-aqbOption" data-outputid="${row.outputId}" id="${controlId}">
                                            ${row.title}
                                        </div>`;
                                        sectionContainer.innerHTML += rowHtml;

                                        let outputId = row.outputId;
                                        if (!editor.drawflow.drawflow.Home.data[_nodeId].outputs.hasOwnProperty(outputId)) {
                                            editor.addMultiListNodeOutput(_nodeId, outputId, row.isFirstOfSection);
                                        }
                                    } else {
                                        existingBtn.textContent = row.Title;
                                        existingBtn.value = row.Title;
                                    }
                                });

                                dvBoxQuetionOptionsButton.appendChild(sectionContainer);
                            });

                            try { editor.updateConnectionNodes('node-' + _nodeId); } catch (e) { }
                        } else {
                            var controlId = 'btnMLOption_' + _data.dynamicListBtnId;
                            var btnOption = document.getElementById(controlId);

                            if (btnOption == null) {
                                var html = `<div class="btn-aqbOption" data-outputid="${index}" id="${controlId}">${_data.buttonLabel}</div>`;
                                dvBoxQuetionOptionsButton.innerHTML += html;

                                var outputKey = 'output_' + _data.sectionId + '_' + _data.dynamicListBtnId;
                                var isFirstOfSection = (_data.isFirstRow === true);

                                if (!editor.drawflow.drawflow.Home.data[_nodeId].outputs.hasOwnProperty(outputKey)) {
                                    editor.addMultiListNodeOutput(_nodeId, outputKey, isFirstOfSection);
                                }
                            } else {
                                btnOption.textContent = _data.buttonLabel;
                                btnOption.value = _data.buttonLabel;
                            }

                            try {
                                editor.updateConnectionNodes('node-' + _nodeId);
                            } catch (e) { }
                        }

                        editor.drawflow.drawflow.Home.data[_nodeId].html =
                            '<div id="dvsetMultiList_' + _nodeId + '" >' +
                            document.getElementById('dvsetMultiList_' + _nodeId).innerHTML +
                            '</div>';
                        flowChat.UpdateFlowData();
                         LoadVariables();
                        try { editor.updateConnectionNodes('node-' + _nodeId); } catch (e) { }
                        saveSetMultiListNode(_nodeId); //  Save node options
                        return false;
                    },
                    error: function (xhr, status, error) {
                        console.error("Error occurred:", status, error);
                        return false;
                    }
                });
                return false;
            } catch (error) {
                console.error("Error in saveData:", error);
            }
            return false;
        }

             function saveSetMultiListNode(nodeId) {
                 let options = [];
                 debugger;
                 document.querySelectorAll(`#dvBoxMultiListButton_${nodeId} .btn-aqbOption`).forEach(btn => {
                     const key = btn.getAttribute("data-outputid");
                     const text = btn.textContent.trim();

                     if (key && text) {
                         options.push({ key: key, text: text });
                     }
                 });

                 let node = editor.getNodeFromId(nodeId);
                 if (node) {
                     node.data.options = options;
                 }

                 console.log(" Saved options:", options);
             }
             // Revised LoadData function
        function LoadData() {
            debugger;
            try {
                var multiListData = JSON.parse(_MultiListData);

                if (multiListData != null) {
                    document.getElementById('header').value = multiListData.Header || '';
                    document.getElementById('body').value = multiListData.Body || '';
                    document.getElementById('footer').value = multiListData.Footer || '';
                    document.getElementById('buttonLabel').value = multiListData.ButtonLabel || '';
                    document.getElementById('BotTitle').value = multiListData.BotTitle || '';
                    document.getElementById('VariableName').value = multiListData.VariableName || '';
                    document.getElementById('VariableErrorMessage').value = multiListData.VariableErrorMessage || '';

                    // Set validation type if exists
                    if (multiListData.VariableValidationType) {
                        $('#ddlVariableValidationType').val(multiListData.VariableValidationType);
                    }

                    // Handle dynamic list checkbox
                    if (multiListData.IsDynamicListEnabled) {
                        document.getElementById('chkDynamicList').checked = true;
                        document.getElementById('txtFetchFromVariable').value = multiListData.FetchFromVariable || '';
                        document.getElementById('txtDynamicItemFilter').value = multiListData.DynamicItemFilter || '';
                        document.getElementById('DynamicListBtnId').value = multiListData.DynamicListBtnId || '';
                    }

                    toggleSectionsVisibility();

                    // Load sections only if not using dynamic list
                    if (!multiListData.IsDynamicListEnabled && multiListData.Sections && multiListData.Sections.length > 0) {
                        const sectionsContainer = document.getElementById('sectionsContainer');

                        multiListData.Sections.forEach((section, index) => {
                            // Reset sectionCount to properly number sections
                            sectionCount = index;
                            addSection(); // This will increment sectionCount

                            // Get the newly added section
                            const newSection = sectionsContainer.lastChild;
                            const uniqueId = newSection.dataset.sectionUniqueId;

                            // Set section title
                            const titleInput = newSection.querySelector(`input[name="sectionTitle-${uniqueId}"]`);
                            if (titleInput && section.SectionTitle) {
                                titleInput.value = section.SectionTitle;
                            }

                            // Add rows
                            if (section.Rows && section.Rows.length > 0) {
                                section.Rows.forEach(row => {
                                    addRow(uniqueId);

                                    const rowsContainer = document.getElementById(`rows-container-${uniqueId}`);
                                    const newRow = rowsContainer.lastChild;

                                    // Set row values
                                    const titleInput = newRow.querySelector(`input[name="rowTitle-${uniqueId}"]`);
                                    const descInput = newRow.querySelector(`input[name="rowDescription-${uniqueId}"]`);

                                    if (titleInput && row.Title) titleInput.value = row.Title;
                                    if (descInput && row.Description) descInput.value = row.Description;
                                });
                            }
                        });
                    }

                    LoadVariables();
                }
            } catch (e) {
                console.error("Error loading data:", e);
            }
        }

             function LoadData() {
                 debugger;
                 try {
                     var multiListData = JSON.parse(_MultiListData);
                     debugger;
                     if (multiListData != null) {
                         document.getElementById('header').value = multiListData.Header;
                         document.getElementById('body').value = multiListData.Body;
                         document.getElementById('footer').value = multiListData.Footer;
                         document.getElementById('buttonLabel').value = multiListData.ButtonLabel;
                         document.getElementById('BotTitle').value = multiListData.BotTitle;
                         document.getElementById('VariableName').value = multiListData.VariableName;
                         document.getElementById('VariableErrorMessage').value = multiListData.VariableErrorMessage;

                         try {
                             if (askQuestionData.VariableValidationType != null && askQuestionData.VariableValidationType != '')
                                 $('#ddlVariableValidationType option[value="' + askQuestionData.VariableValidationType + '"]').attr("selected", "selected");
                         } catch (e) {  }
                         if (!multiListData.IsDynamicListEnabled) {
                             if (multiListData.Sections != null && multiListData.Sections.length > 0) {
                                 const sectionsContainer = document.getElementById('sectionsContainer');
                                 multiListData.Sections.forEach((item) => {

                                     sectionCount++;
                                     const sectionDiv = document.createElement('div');
                                     sectionDiv.className = 'section';
                                     sectionDiv.id = `section-${sectionCount}`;
                                     const rowsHTML = document.createElement('div');
                                     if (item.Rows != null && item.Rows.length > 0) {
                                         item.Rows.forEach((itemRow) => {
                                             totalRowCount++;
                                             const rowDiv = document.createElement('div');
                                             rowDiv.id = `rows-container-${sectionCount}`;
                                             rowDiv.className = 'row';
                                             rowDiv.innerHTML = `
                                                                                                                           <input type="hidden" class="form-control" name="rowId-${sectionCount}" value="${itemRow.Id}" />
                                                                                                                           <input type="text" maxlength="24" class="form-control" name="rowTitle-${sectionCount}" value="${itemRow.Title}" placeholder="Enter Row Title" required /><span class="text-sm">max 24 charectors allowed</span>
                                                                                                                           <input type="text" maxlength="72" class="form-control" name="rowDescription-${sectionCount}" value="${itemRow.Description}" placeholder="Enter Description" required /><span class="text-sm">max 72 charectors allowed</span>
                                                                                                                           <button type="button" onclick="removeRow(this)"><i class="fa fa-trash" aria-hidden="true"></i></button>
                                                                                                                       `;
                                             rowsHTML.appendChild(rowDiv);
                                         });
                                     }
                                     else {
                                         const rowDiv = document.createElement('div');
                                         rowDiv.id = `rows-container-${sectionCount}`;
                                         rowDiv.className = 'row';
                                         rowDiv.innerHTML = ``;
                                         rowsHTML.appendChild(rowDiv);
                                     }
                                     sectionDiv.innerHTML = `
                                                                                                                                    <label>Section ${sectionCount} Title:</label>
                                                                                                                                    <input type="hidden" class="form-control" id="hfsectionId-${sectionCount}" name="hfsectionId-${sectionCount}" value="${item.Id}" />
                                                                                                                                    <input type="text" maxlength="24" class="form-control sectionTitle" name="sectionTitle-${sectionCount}" value="${item.SectionTitle}" placeholder="Enter section title" required /><span class="text-sm">max 24 charectors allowed</span>
                                                                                                                                    ${rowsHTML.innerHTML}
                                                                                                                                    <button type="button" title="Add New Row" onclick="addRow(${sectionCount})"><i class="fa fa-plus" aria-hidden="true"></i></button>
                                                                                                                                    <button type="button" onclick="removeSection(${sectionCount})" style="background-color:#dc3545;"><i class="fa fa-trash" aria-hidden="true"></i></button>
                                                                                                                                `;
                                     sectionsContainer.appendChild(sectionDiv);

                                 });
                             }
                         } else {
                             document.getElementById('chkDynamicList').checked  = multiListData.IsDynamicListEnabled;
                             document.getElementById('txtFetchFromVariable').value = multiListData.FetchFromVariable;
                             document.getElementById('txtDynamicItemFilter').value = multiListData.DynamicItemFilter;
                             document.getElementById('DynamicListBtnId').value = multiListData.DynamicListBtnId;
                             toggleSectionsVisibility();
                              LoadVariables();
                         }

                     }
                 } catch (e) { }
             }
    
        function initTextEditorForField(fieldId) {
            const textarea = document.getElementById(fieldId);
            const boldBtn = document.getElementById(`bold_${fieldId}`);
            const italicBtn = document.getElementById(`italic_${fieldId}`);
            const strikeBtn = document.getElementById(`strike_${fieldId}`);
            const codeBtn = document.getElementById(`code_${fieldId}`);
            const emojiBtn = document.getElementById(`emojiButton_${fieldId}`);
            const emojiPicker = document.getElementById(`emojiPicker_${fieldId}`);

            function wrapText(prefix, suffix) {
                const start = textarea.selectionStart;
                const end = textarea.selectionEnd;
                const text = textarea.value;
                const selected = text.slice(start, end);

                const isEmpty = start === end;

                if (isEmpty) {
                    // Insert empty formatting like
                    const newText = text.slice(0, start) + prefix + suffix + text.slice(end);
                    textarea.value = newText;
                    const cursorPosition = start + prefix.length;
                    textarea.setSelectionRange(cursorPosition, cursorPosition);
                } else {
                    // Wrap selected text
                    const newText = text.slice(0, start) + prefix + selected + suffix + text.slice(end);
                    textarea.value = newText;
                    textarea.setSelectionRange(start + prefix.length, end + prefix.length);
                }

                textarea.focus();
            }

            // Formatting buttons
            boldBtn?.addEventListener('click', () => wrapText('*', '*'));
            italicBtn?.addEventListener('click', () => wrapText('_', '_'));
            strikeBtn?.addEventListener('click', () => wrapText('~', '~'));
            codeBtn?.addEventListener('click', () => wrapText('`', '`'));

            // Toggle emoji picker positionally
            emojiBtn?.addEventListener('click', (e) => {
                e.stopPropagation();
                emojiPicker.style.display = emojiPicker.style.display === 'none' ? 'block' : 'none';

                const rect = emojiBtn.getBoundingClientRect();
                const pickerHeight = 300;
                const spaceBelow = window.innerHeight - rect.bottom;
                const spaceAbove = rect.top;

                emojiPicker.style.left = '-82px';

                if (spaceBelow < pickerHeight && spaceAbove > pickerHeight) {
                    emojiPicker.style.top = 'auto';
                    emojiPicker.style.bottom = `${emojiBtn.offsetHeight}px`;
                } else {
                    emojiPicker.style.bottom = 'auto';
                    emojiPicker.style.top = `${emojiBtn.offsetHeight}px`;
                }
            });

            // Insert emoji into textarea
            emojiPicker?.addEventListener('emoji-click', (e) => {
                const emoji = e.detail.unicode;
                const start = textarea.selectionStart;
                const end = textarea.selectionEnd;
                textarea.setRangeText(emoji, start, end, 'end');
                textarea.focus();
            });

            // Close emoji picker when clicking outside
            document.addEventListener('click', (e) => {
                if (!emojiPicker.contains(e.target) && !emojiBtn.contains(e.target)) {
                    emojiPicker.style.display = 'none';
                }
            });

            // Hide picker on window resize/scroll
            window.addEventListener('resize', () => emojiPicker.style.display = 'none');
            window.addEventListener('scroll', () => emojiPicker.style.display = 'none');
        }

        // Initialize for each static textarea
        ["BotTitle", "header", "body", "footer"].forEach(id => initTextEditorForField(id));
   


        function validatePlainTextOnly(textareaId, errorId) {
            const textarea = document.getElementById(textareaId);
            const errorMsg = document.getElementById(errorId);

            textarea.addEventListener('input', () => {
                const invalidChars = /[*_~`]/;
                if (invalidChars.test(textarea.value)) {
                    errorMsg.style.display = 'block';
                } else {
                    errorMsg.style.display = 'none';
                }
            });
        }

        // Apply to both header and footer
        validatePlainTextOnly('header', 'headerError');
        validatePlainTextOnly('footer', 'footerError');
  
