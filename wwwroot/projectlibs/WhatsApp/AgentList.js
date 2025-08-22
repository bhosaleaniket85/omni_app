document.addEventListener("DOMContentLoaded", function () {
    agentManager.init();
});
const agentManager = {
    cache: {
        agentList: []
    },

    init: function () {
        this.cacheDOM();
        this.bindEvents();
    },

    cacheDOM: function () {
        this.cache.filterButton = document.getElementById('btnFilter');
        this.cache.clearButton = document.getElementById('btnClear');
        this.cache.agentNameInput = document.getElementById("FilterAgentName");
        this.cache.agentNumberInput = document.getElementById("FilterAgentNumber");
        this.cache.gridElement = document.querySelector(".mvc-grid");
        this.cache.agentConfigModal = document.getElementById("agentConfigModal");//Agent Config model
        this.cache.newChannelButton = document.getElementById('btnNewChannel');//Under the channel tab (add new channel)
        this.cache.newAttributeButton = document.getElementById('btnNewAttribute');//Under the attribute tab (add new attribute)
        this.cache.addNewAgentModel = document.getElementById('addEditAgentModal');
        this.cache.saveAgentBtn = document.getElementById('saveAgentBtn');

        this.cache.agentName = document.getElementById("AgentName");
        this.cache.agentNumber = document.getElementById("MobileNumber");
        this.cache.agentEmailId = document.getElementById("EmailId");
        // this.cache.agentPassword = document.getElementById("Password");
        // this.cache.agentAccountExpiryDate = document.getElementById("AccountExpiryDate");
        this.cache.agentNameError = document.getElementById('AgentName-error');
        this.cache.mobileNumberError = document.getElementById('MobileNumber-error');
        this.cache.emailError = document.getElementById('EmailId-error');
        //this.cache.hfagentPassword = document.getElementById("hfagentPassword");
        //this.cache.hfUserId = document.getElementById("UserId");
        this.cache.hfAgentId = document.getElementById("hfAgentId");
        this.isAttributeTabLoaded = false;
    },

    bindEvents: function () {
        if (!this.cache.filterButton || !this.cache.clearButton || !this.cache.gridElement) return;

        this.cache.filterButton.addEventListener('click', () => {
            this.applyFilter();
        });

        this.cache.clearButton.addEventListener('click', () => {
            this.clearFilter();
        });

        // Bind global window functions
        window.submitAddAgentForm = this.addNewAgent.bind(this);
        window.AgentConfigActionClicked = this.loadAgentConfig.bind(this);
        window.OnEditActionClicked = this.editAgent.bind(this);
        window.OnDeleteActionClicked = this.deleteAgent.bind(this);
        window.LoginAsAgentClicked = this.loginAgent.bind(this);
        window.ShowHidePassword = this.togglePassword.bind(this);
        window.OpenAddAgentModal = this.openAgentModal.bind(this);
        window.saveChannel = this.addAgentChannel.bind(this);
        window.saveAttribute = this.addAttribute.bind(this);
        window.handleDeleteChannelAction = this.deleteAgentChannel.bind(this);
        window.handleDeleteAttributeAction = this.deleteAgentAttribute.bind(this);

        this.cache.newChannelButton.addEventListener('click', () => {
            this.openChannelModal();
        });
        this.cache.newAttributeButton.addEventListener('click', () => {
            this.openAttributeModal();
        });
        this.cache.agentName.addEventListener('input', this.validateFieldUniqueness.bind(this, 'agentName'));
        this.cache.agentNumber.addEventListener('input', this.validateFieldUniqueness.bind(this, 'mobileNumber'));
        this.cache.agentEmailId.addEventListener('input', this.validateFieldUniqueness.bind(this, 'emailId'));
        const ddl = document.getElementById("ddlChannels");
        if (ddl) {
            ddl.addEventListener("change", this.validateChannelSelection.bind(this));
        }
        // On click AttributeTab binding Attribute partialview
        $('a[data-bs-toggle="pill"]').on('shown.bs.tab', (e) => {
            const target = $(e.target).attr('href');
            if (target === '#tabUserAttribute' && !this.isAttributeTabLoaded) {
                this.AttributeTabLoaded();
            }
        });
        // Toggle switch binding
        $(document).on('change', '.toggle-status', this.toggleStatus.bind(this));
    },

    /*//Start block for filters*/
    applyFilter: function () {
        const { gridElement, agentNameInput, agentNumberInput } = this.cache;
        if (!gridElement) return;

        const grid = new MvcGrid(gridElement);
        grid.url.searchParams.set("agentName", agentNameInput?.value.trim() || "");
        grid.url.searchParams.set("agentNumber", agentNumberInput?.value.trim() || "");
        grid.reload();
    },
    clearFilter: function () {
        const { gridElement, agentNameInput, agentNumberInput } = this.cache;
        if (!gridElement) return;

        if (agentNameInput) agentNameInput.value = "";
        if (agentNumberInput) agentNumberInput.value = "";

        const grid = new MvcGrid(gridElement);
        grid.url.searchParams.set("agentName", "");
        grid.url.searchParams.set("agentNumber", "");
        grid.reload();
    },
    /*//End block for filters*/


    /*//Start block for reset form, validate field, toggle password,open agent model, Add New Agent, edit agent, delete agent*/
    resetForm: function () {
        const $form = $('#AddOrEditForm');
        // Clear form inputs (same as ClearData())
        $form.find(':input:not(:submit)').val('');
        $form.find(':checkbox, :radio').prop('checked', false);
        // Reset hidden password field
        $('#hfagentPassword, #WAAgentId, #UserId').val('');
        // Hide all error messages
        this.cache.addNewAgentModel.querySelectorAll('.error-message').forEach(el => {
            el.style.display = 'none';
            el.innerText = '';// clear previous error text
        });
    },
    validateFieldUniqueness: function (field) {
        let inputValue = "";
        let errorElement = null;
        let listKey = ""; // field in the agent list to compare with
        let displayName = ""; // for user-friendly error

        switch (field) {
            case 'agentName':
                inputValue = this.cache.agentName.value.trim().toLowerCase();
                errorElement = this.cache.agentNameError;
                listKey = 'agentName';
                displayName = "Agent name";
                break;

            case 'mobileNumber':
                inputValue = this.cache.agentNumber.value.trim().toLowerCase();
                errorElement = this.cache.mobileNumberError;
                listKey = 'mobileNumber';
                displayName = "Mobile number";
                break;

            case 'emailId':
                inputValue = this.cache.agentEmailId.value.trim().toLowerCase();
                errorElement = this.cache.emailError;
                listKey = 'emailId';
                displayName = "Email ID";
                break;

            default:
                showNotification('warning', "Invalid field name for validation");
                return;
        }

        // Skip short values (for name only)
        if (field === "agentName" && inputValue.length < 3) {
            errorElement.style.display = "none";
            return;
        }
        // Check if value exists in cached agent list
        const exists = this.cache.agentList.some(agent =>
            agent[listKey] && agent[listKey].toLowerCase() === inputValue
        );

        if (exists) {
            errorElement.innerText = `${displayName} already in use. Try a different one`;
            errorElement.style.display = 'block';
            this.cache.saveAgentBtn.disabled = true;
        }
        else {
            errorElement.innerText = "";
            errorElement.style.display = 'none';

            // Re-enable button only if all fields are valid (no other visible error)
            const hasOtherErrors = Array.from(this.cache.addNewAgentModel.querySelectorAll('.error-message'))
                .some(e => e.style.display === 'block');

            this.cache.saveAgentBtn.disabled = hasOtherErrors;
        }
    },
    togglePassword: function (btn) {
        const hiddenPassword = document.getElementById('hfagentPassword')?.value;
        var agentPassword = document.getElementById("Password");
        if (btn.title === "show") {
            agentPassword.type = "text";
            // Only show real password if it's available (edit mode)
            if (hiddenPassword && hiddenPassword !== "********") {
                agentPassword.value = hiddenPassword;
            }
            //agentPassword.type = obj.title === "show" ? "text" : "password";
            btn.innerHTML = '<i class="fa fa-eye-slash"></i>';
            btn.title = "hide";
        }
        else {
            agentPassword.type = "password";
            if (hiddenPassword && hiddenPassword !== "********") {
                agentPassword.value = "********";
            }
            else {
                agentPassword = agentPassword.value;
            }
            btn.innerHTML = '<i class="fa fa-eye"></i>';
            btn.title = "show";
        }
    },
    openAgentModal: function () {
        const modal = new bootstrap.Modal(document.getElementById('addEditAgentModal'));
        $('#addAgentModalLabel').text('Add Agent');

        this.resetForm();
        this.cache.saveAgentBtn.disabled = false;
        modal.show();
        setTimeout(() => {
            this.cache.agentName?.focus();
        }, 200);
        const passwordInput = document.querySelector('input[name="Password"]');
        if (passwordInput) {
            passwordInput.type = "password";
        }
        $.ajax({
            url: "/WAMessage/AgentList/GetAgentList",
            type: "GET",
            success: function (list) {
                if (list && list.length > 0) {
                    this.cache.agentList = list; // ✅ store it for later use
                }
                else {
                    showNotification('warning', 'No agents found.');
                    this.cache.agentList = []; // fallback
                }
            }.bind(this),
            error: function (xhr) {
                showNotification('danger', "Error: " + xhr.responseText);
            }
        });
    },
    addNewAgent: function () {
        // Basic validation
        const number = document.getElementById("MobileNumber").value;
        const email = document.getElementById("EmailId").value;
        if (!number) {
            showNotification('danger', "Mobile number cannot be blank");
            return;
        }

        if (!email) {
            showNotification('danger', "Email ID cannot be blank");
            return;
        }
    },
    editAgent: function (id) {
        //var modal = new bootstrap.Modal(document.getElementById('addEditAgentModal'));
        $('#addEditAgentModal').modal('show');
        $('#addAgentModalLabel').text('Edit Agent');
        const PlaceHolderElement = $('#dvAddEditAgent');
        let formData = {
            agentId: id
        };
        const url = '/WAMessage/AgentList/GetAgent';
        $.get(url, formData, function (data) {
            PlaceHolderElement.html(data);
            const passwordValue = document.getElementById('hfagentPassword')?.value;
            const passwordInput = document.querySelector('input[name="Password"]');
            if (passwordInput && passwordValue) {
                passwordInput.value = "********";
                passwordInput.type = "password";
            }
            $('#addEditAgentModal').modal('show');
        });
    },
    deleteAgent: function (id) {
        Swal.fire({
            title: 'Are you sure, You want to delete this record?',
            text: "You won't be able to revert this!",
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: 'var(--ar-primary)',
            cancelButtonColor: 'var(--ar-danger)',
            confirmButtonText: 'Yes, delete it!'
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: "/WAMessage/AgentList/DeleteAgent",
                    type: "POST",
                    data: { agentId: id },
                    success: (response) => {
                        if (response && response.startsWith("Success#")) {
                            const grid = new MvcGrid(this.cache.gridElement);
                            grid.reload();
                            showNotification('success', response.split("#")[1]);
                        }
                        else {
                            showNotification('danger', response.split("#")[1] || "An error occurred.");
                        }
                    },
                    error: function (xhr, response) {
                        showNotification('danger', "Error: " + response.message);
                    }
                });
            }
        });
    },
    /*//End block for reset form, validate field, toggle password, open agent model, Add New Agent, edit agent, delete agent*/


    /*//Start block for Agent Config*/
    loadAgentConfig: function (id) {
        const userId = document.getElementById("hfUserId")?.value || 0;
        const form = document.getElementById('newChannelForm');
        if (form) {
            form.style.display = 'none'; // show the div
        }
        this.cache.hfAgentId.value = id;
        //document.getElementById("hfAgentId").value = id;
        $.ajax({
            url: '/WAMessage/AgentList/GetAgentChannelList',
            type: 'GET',
            data: { agentId: id },
            success: function (html) {
                $('#agentConfigModal').modal("show");
                $('#channelListContainer').html(html);
                // Store existing channel values (assuming each item has a channel)
                const existingChannelIds = [];
                document.querySelectorAll('#channelListContainer .mvc-grid tbody tr').forEach(row => {
                    const firstCell = row.querySelector('td'); // first <td> is Channel
                    if (firstCell) {
                        //const channel = firstCell.innerText.trim();
                        //if (channel) {
                        //    existingChannelIds.push(channel);
                        //}
                        const span = firstCell.querySelector('span');
                        const channel = span?.innerText.trim();
                        const channelId = span?.getAttribute('id');
                        if (channel && channelId) {
                            existingChannelIds.push({ text: channel, value: channelId });
                        }
                    }
                });
                agentManager.cache.existingChannelIds = existingChannelIds;

                // Fill agent channel dropdown also
                const ddlAgentChannels = document.getElementById('ddlAgentChannels');
                ddlAgentChannels.innerHTML = '';
                const defaultOption = new Option("Select Channel", "0");
                ddlAgentChannels.appendChild(defaultOption.cloneNode(true));
                existingChannelIds.forEach(c => {
                    ddlAgentChannels.appendChild(new Option(c.text, c.value));
                });
            },
            error: function () {
                $('#channelListContainer').html('<div class="text-danger">Data not found.</div>');
            }
        });
    },
    /*//End block for Agent Config*/

    /*//Start block for Agent channel*/
    validateChannelSelection: function () {
        const channelDD = document.getElementById("ddlChannels");
        const channelId = channelDD?.value;
        const selectedChannel = channelDD?.options[channelDD.selectedIndex]?.text;
        const errorDiv = document.getElementById("channel-error");
        const saveBtn = document.getElementById("channelSaveBtn");

        if (!selectedChannel) {
            errorDiv.style.display = "none";
            return;
        }

        const alreadyExists = this.cache.existingChannelIds?.includes(selectedChannel);

        if (alreadyExists) {
            errorDiv.innerText = "This channel is already assigned.";
            errorDiv.style.display = "block";
            saveBtn.disabled = true;
        } else {
            errorDiv.innerText = "";
            errorDiv.style.display = "none";
            saveBtn.disabled = false;
        }
    },
    openChannelModal: function () {
        const form = document.getElementById('newChannelForm');
        if (form) {
            form.style.display = 'block'; // show the div
            this.loadChannelDropdown();
        }
        // Scroll into view if the form is far down
        // form.scrollIntoView({ behavior: "smooth" });
    },
    loadChannelDropdown: function (selectedValue = "0") {
        $.ajax({
            url: '/WAMessage/AgentList/GetActiveChannels',
            method: 'GET',
            success: function (data) {
                const $ddl = $('#ddlChannels');
                $ddl.empty();

                data.forEach(item => {
                    $ddl.append(
                        $('<option>', {
                            value: item.value,
                            text: item.text,
                            selected: item.value === selectedValue
                        })
                    );
                });
            },
            error: function () {
                showNotification('danger', 'Failed to load channels.');
            }
        });
    },
    addAgentChannel: function () {
        //const agentId = document.getElementById("hfAgentId")?.value;
        const agentId = this.cache.hfAgentId.value;
        const channelDD = document.getElementById("ddlChannels");
        const channelId = channelDD?.value;
        const channel = channelDD?.options[channelDD.selectedIndex]?.text;
        const templateText = document.getElementById("agentTemplateText")?.value;
        //const attributes = document.getElementById("agentAttributes")?.value;
        const isAssignAllChats = document.getElementById("chkIsAssignAllChats")?.checked;
        // Collect time slot data
        const days = [
            { id: "Sunday", chk: "chkSunday", start: "txtSunStartTime", end: "txtSunEndTime" },
            { id: "Monday", chk: "chkMonday", start: "txtMonStartTime", end: "txtMonEndTime" },
            { id: "Tuesday", chk: "chkTuesday", start: "txtTueStartTime", end: "txtTueEndTime" },
            { id: "Wednesday", chk: "chkWednesday", start: "txtWedStartTime", end: "txtWedEndTime" },
            { id: "Thursday", chk: "chkThursday", start: "txtThuStartTime", end: "txtThuEndTime" },
            { id: "Friday", chk: "chkFriday", start: "txtFriStartTime", end: "txtFriEndTime" },
            { id: "Saturday", chk: "chkSaturday", start: "txtSatStartTime", end: "txtSatEndTime" },
        ];
        let timeSlotArray = [];
        days.forEach(day => {
            const isChecked = document.getElementById(day.chk)?.checked;
            if (isChecked) {
                const openTime = document.getElementById(day.start)?.value || "00:00";
                const closeTime = document.getElementById(day.end)?.value || "00:00";
                timeSlotArray.push({
                    Day: day.id,
                    OpenTime: openTime,
                    CloseTime: closeTime
                });
            }
        });
        const model = {
            AgentId: parseInt(agentId),
            WAChannelId: parseInt(channelId),
            Channel: parseInt(channel),
            AutoReplyTemplateText: templateText,
            //Attributes: attributes,
            IsAssignAllChats: isAssignAllChats,
            ToAgentChatAssignId: agentId,
            TimeSlot: JSON.stringify(timeSlotArray)
        };
        $.ajax({
            url: '/WAMessage/AgentList/addAgentChannel',
            type: 'POST',
            data: model,
            success: function (response) {
                if (response.success) {
                    showNotification("success", response.message || "Channel saved successfully.");
                    $('#newChannelForm').hide();
                    // const id= document.getElementById("hfAgentId").value;
                    const id = this.cache.hfAgentId.value;
                    agentManager.loadAgentConfig(id); // reload channel list
                } else {
                    showNotification("danger", response.message || "Something went wrong.");
                }
            },
            error: function (xhr) {
                showNotification("danger", "Error: " + xhr.responseText);
            }
        });
    },
    deleteAgentChannel: function (id) {
        Swal.fire({
            title: 'Are you sure, You want to delete this record?',
            text: "You won't be able to revert this!",
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: 'var(--ar-primary)',
            cancelButtonColor: 'var(--ar-danger)',
            confirmButtonText: 'Yes, delete it!'
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: "/WAMessage/AgentList/DeleteAgentChannel",
                    type: "POST",
                    data: { agentChannelId: id },
                    success: (response) => {
                        if (response && response.startsWith("Success#")) {
                            const grid = new MvcGrid(this.cache.gridElement);
                            grid.reload();
                            showNotification('success', response.split("#")[1]);
                        }
                        else {
                            showNotification('danger', response.split("#")[1] || "An error occurred.");
                        }
                    },
                    error: function (xhr, response) {
                        showNotification('danger', "Error: " + response.message);
                    }
                });
            }
        });
    },
    /*//End block for Agent channel*/

    /*//Start block for Agent attribute*/
    AttributeTabLoaded: function () {
        const id = this.cache.hfAgentId.value;
        $.ajax({
            url: '/WAMessage/AgentList/GetAttributeList',
            type: 'GET',
            data: { agentId: id },
            success: function (html) {
                $('#attributeListContainer').html(html);
                this.isAttributeTabLoaded = true;
            },
            error: function () {
                $('#attributeListContainer').html('<div class="text-danger">Failed to load attributes.</div>');
            }
        });
    },
    openAttributeModal: function () {
        const form = document.getElementById('newAttributeForm');
        if (form) {
            form.style.display = 'block'; // show the div
            //const agentId= document.getElementById("hfAgentId").value;
            const agentId = this.cache.hfAgentId.value;
        }
        // Scroll into view if the form is far down
        // form.scrollIntoView({ behavior: "smooth" });
    },
    addAttribute: function () {
        const agentId = this.cache.hfAgentId.value;
        const attribute = document.getElementById("agentAttributes")?.value;
        const channelDD = document.getElementById("ddlAgentChannels");
        const channelId = channelDD?.value;
        const channel = channelDD?.options[channelDD.selectedIndex]?.text;
        const status = document.getElementById("chkStatus")?.checked;
        const model = {
            AgentId: agentId,
            AttributeName: attribute,
            WABANumber: channel,
            Status: status
        };
        $.ajax({
            url: '/WAMessage/AgentList/addAttribute',
            type: 'POST',
            data: model,
            success: function (response) {
                if (response.success) {
                    showNotification("success", response.message || "Attribute saved successfully.");
                    $('#newAttributeForm').hide();
                    const id = document.getElementById("hfAgentId").value;
                    $("#attributeListContainer").load("/WAMessage/AgentList/GetAttributeList?agentId=" + id);
                   // agentManager.AttributeTabLoaded(id); // reload attribute list
                } else {
                    showNotification("danger", response.message || "Something went wrong.");
                }
            },
            error: function (xhr) {
                showNotification("danger", "Error: " + xhr.responseText);
            }
        });
    },
    toggleStatus: function (event) {
        const checkbox = event.target;
        const agentAttributeId = checkbox.dataset.id;
        const status = checkbox.checked ? true : false;

        $.ajax({
            url: '/WAMessage/AgentList/UpdateAttributeStatus',
            type: 'POST',
            data: { agentAttributeId: agentAttributeId, status: status },
            success: function (response) {
                showNotification('success', 'Status updated successfully');
            },
            error: function () {
                showNotification('danger', 'Error updating status');
            }
        });
    },
    deleteAgentAttribute: function (id) {
        Swal.fire({
            title: 'Are you sure, You want to delete this record?',
            text: "You won't be able to revert this!",
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: 'var(--ar-primary)',
            cancelButtonColor: 'var(--ar-danger)',
            confirmButtonText: 'Yes, delete it!'
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: "/WAMessage/AgentList/DeleteAgentAttribute",
                    type: "POST",
                    data: { agentChannelId: id },
                    success: (response) => {
                        if (response && response.startsWith("Success#")) {
                            //new MvcGrid(document.querySelector('.mvc-grid[data-name="agentAttributeGrid"]')).reload();
                            const agentId = document.getElementById("hfAgentId").value;
                            $("#attributeListContainer").load("/WAMessage/AgentList/GetAttributeList?agentId=" + agentId);
                            // const gridEl = document.querySelector('.mvc-grid[data-name="agentAttributeGrid"]');
                            // if (gridEl) {
                            //// gridEl.mvcgrid.reload(); 
                            //     const gridInstance = new MvcGrid(gridEl); // safer way
                            //     gridInstance.reload(); //  reload only the grid, no full page
                            // }
                            showNotification('success', response.split("#")[1]);
                        }
                        else {
                            showNotification('danger', response.split("#")[1] || "An error occurred.");
                        }
                    },
                    error: function (xhr, response) {
                        showNotification('danger', "Error: " + response.message);
                    }
                });
            }
        });
    },
    /*//End block for Agent attribute*/


    /*//Start block for Login Agent*/
    loginAgent: function (id) {
        if (id != "" && id != undefined && id > 0) {
            const url = '/WAMessage/AgentList/LoginAsUser';
            $.post(url, { userId: id }, function (response) {
                if (response.returnUrl) {
                    location.href = response.returnUrl;
                    showNotification('success', response.message);
                } else {
                    showNotification('error', 'An error occurred while logging in.');
                }
            }).fail(function (jqXHR, textStatus, errorThrown, response) {
                showNotification('error', 'An error occurred while logging in ' + response.message);
            });
        }
        else {
            $('#divCard').hide();
        }
    },
    /*//End block for Login Agent*/

};
