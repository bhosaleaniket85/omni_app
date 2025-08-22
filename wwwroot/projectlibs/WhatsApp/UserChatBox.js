document.addEventListener("DOMContentLoaded", function () {
    chatManager.init();
});

const chatManager = {
    cache: {
        selectedChatType: "All", // default chat type
        currentChatId: null,
        templateList: []
    },
    init: function () {
        // Call on page load
        this.cacheDOM();
        this.bindEvents();
        this.bindUserChannels();
        this.toggleFooterDiv();
        this.fetchTemplates();
    },
    cacheDOM: function () {
        this.cache.chatMessageTemplate = document.getElementById('chat-message-template');
        this.cache.chatWindow = document.getElementById('chat-messages'); // Main chat window
        //this.cache.chatWindowScroll = document.getElementById('scrollDiv');
        this.cache.searchInput = document.getElementById('searchInput');
        this.cache.userInfoModel = document.querySelector('.open-user-info');

        this.cache.searchTemplateInput = document.getElementById("searchTemplateInput");


    },
    bindEvents: function () {
    // Bind global window functions
    window.chatBtnClick = this.handleChatTypeClick.bind(this);

    // Bind click on chat items
    this.cache.chatMessageTemplate.addEventListener('click', (event) => {
        const target = event.target.closest('.chat-user-item');

        if (target) {
            event.preventDefault();

            // Remove active class from all items
            document.querySelectorAll('.chat-user-item.active').forEach(item => {
                item.classList.remove('active');
            });

            // Add active class to clicked item
            target.classList.add('active');

            const waInboxId = target.dataset.wainboxid;
            const profileName = target.dataset.profilename || "Unknown";
            const senderNumber = target.dataset.sendernumber || "";

            chatManager.loadUserChat(waInboxId, profileName, senderNumber);
        }
    });



        // for search input typing
        if (this.cache.searchInput) {
            let debounceTimer;
            this.cache.searchInput.addEventListener('input', function () {
                clearTimeout(debounceTimer);

                debounceTimer = setTimeout(function () {
                    const query = chatManager.cache.searchInput.value.trim();
                    const selectedChannel = document.getElementById('userChannelDropdown')?.value || '';
                    const chatType = chatManager.cache.selectedChatType || "All";

                    // Only call if 3 or more characters
                    if (query.length >= 3) {
                        // Perform filtered search
                        chatManager.loadWebChats(selectedChannel, chatType, query);
                    }
                    else if (query.length === 0) {
                        // Reload full list if input is cleared
                        chatManager.loadWebChats(selectedChannel, chatType, "");
                    }
                }, 300); // debounce delay
            });
        }

        document.addEventListener('click', function (e) {
            if (e.target.closest('.open-user-info')) {
                chatManager.openUserInfoModel.call(e.target.closest('.open-user-info'));
            }
        });

        document.getElementById("btnAssignChat")?.addEventListener("click", async function () {
            const assignRow = document.getElementById("assignAgentRow");
            const dropdown = document.getElementById("agentDropdown");

            if (!assignRow || !dropdown) return;
            assignRow.classList.remove("d-none"); // show the row

            // Clear and show loading
            dropdown.innerHTML = `<option value="">Loading agents...</option>`;
            var url = '/WAMessage/UserChatBox/GetAgentsForUser';
            $.ajax({
                url: url,
                type: 'GET',
                contentType: "application/json; charset=utf-8",
                dataType: "json",
                success: function (result) {
                    if (result && result.length > 0) {
                        dropdown.innerHTML = `<option value="">Select Agent</option>`;
                        result.forEach(function (agent) {
                            const opt = document.createElement("option");
                            opt.value = agent.id;
                            opt.textContent = agent.name;
                            dropdown.appendChild(opt);
                        });
                    } else {
                        dropdown.innerHTML = `<option value="">No agents available</option>`;
                    }
                },
                error: function (xhr, status, error) {
                    showNotification('danger', "Error loading agents:" + error);
                    dropdown.innerHTML = `<option value="">Failed to load</option>`;
                }
            });
        });
        document.getElementById("btnSendAssignment")?.addEventListener("click", function () {
            const selectedAgentId = document.getElementById("agentDropdown")?.value;
            const userInfo = chatManager.cache.userInfoMap; // fetch from cache
            if (!selectedAgentId || !userInfo || userInfo.size === 0) {
                showNotification('danger', "Please select an agent and ensure User number is available.");
                return;
            }
            // Get the first value from the Map
            const userData = Array.from(userInfo.values())[0];
            // Call with agent ID and number
            chatManager.assignChatsToAgent(selectedAgentId, userData.number);
        });

        document.getElementById("btnExportChat")?.addEventListener("click", function () {
            console.log("Export Chat Clicked");
        });

        document.getElementById("btnBlockUser")?.addEventListener("click", function () {
            console.log("Block User Clicked");
        });

        this.cache.searchTemplateInput.addEventListener("input", function () {
            const keyword = this.value.toLowerCase();
            chatManager.filterTemplates(keyword);
        });

    },

    toggleFooterDiv: function (status) {
        const footerDiv = document.getElementsByClassName('card-footer');
        const shownItem = document.querySelector('.accordion-item.show');
        // If any accordion item is shown, hide it
        if (shownItem) {
            shownItem.classList.remove('show');
        }
        if (footerDiv.length === 0) return; // exit if not found
        if (status == 'show') {
            footerDiv[0].style.display = 'block';
        }
        else {
            footerDiv[0].style.display = 'none';
        }
    },

    handleChatTypeClick: function (chatType, clickedButton) {
        // Store selected chat type
        this.cache.selectedChatType = chatType;

        // Reset all buttons
        $("#chatTypeBtnDiv button")
            .removeClass("active btn-info")
            .addClass("btn-outline-secondary");

        // Highlight the clicked one
        $(clickedButton)
            .addClass("active btn-info")
            .removeClass("btn-outline-secondary");

        // Clear search input
        $('#searchInput').val('');
        chatManager.toggleFooterDiv('hide');
        // Load new chats
        const selectedChannel = document.getElementById('userChannelDropdown')?.value || '';
        chatManager.loadWebChats(selectedChannel, chatType, "");
    },
    bindUserChannels: function () {
        $.ajax({
            type: "GET",
            url: `/WAMessage/UserChatBox/GetChannels`,
            //contentType: "application/json; charset=utf-8",
            //dataType: "json",
            // success: function (response) {
            success: (response) => {
                var userChannels = response.map(channel => channel.wabaNumber);
                userChannels.unshift("All");
                const $dropdown = $('#userChannelDropdown');
                $dropdown.empty(); // Clear previous options
                // Add options
                userChannels.forEach(function (channel) {
                    const option = $('<option>').val(channel).text(channel);
                    $dropdown.append(option);
                });
                // Re-initialize select2 if used
                if ($dropdown.hasClass('select2')) {
                    $dropdown.select2(); // Re-initialize to refresh options
                }

                const selectedChannel = $dropdown.val(); // First/default value
                //const selectedChannel = chatManager.cache.selectedChannel || "All";
                $dropdown.val(selectedChannel).trigger('change.select2');

                //// Save:
                //localStorage.setItem("selectedChannel", newSelected);
                //// Load:
                //const selectedChannel = localStorage.getItem("selectedChannel") || "All";


                const chatType = $("#chatTypeBtnDiv").find('a.active').attr("id") || chatManager.cache.selectedChatType;

                chatManager.getChatCount(selectedChannel, chatType);
                //chatManager.loadWebChats(selectedChannel, chatType, "");

                // Bind change event
                $dropdown.off('change').on('change', function () {
                    const newSelected = $(this).val();
                    chatManager.cache.selectedChannel = newSelected; // Update cache if needed
                    const activeChatType = $("#chatTypeBtnDiv").find('a.active').attr("id") || chatManager.cache.selectedChatType;
                    chatManager.loadWebChats(newSelected, activeChatType, "");
                });
            },
            error: function (xhr, status, error) {
                showNotification('danger', 'Error fetching user channels:', error);
            }
        });
    },

    getChatCount: function (selectedChannel, chatType = null) {
        var url = '/WAMessage/UserChatBox/GetChatCount?channel=' + selectedChannel + '&chatType=' + chatType;
        $.ajax({
            type: "POST",
            url: url,
            contentType: "application/json; charset=utf-8",
            dataType: "json",
            success: function (response) {
                if (response != null) {
                    $('#badge-all').text(response.allCount || 0);
                    $('#badge-unread').text(response.unReadChatCount || 0);
                    $('#badge-assigned').text(response.assignedCount || 0);
                    $('#badge-unassigned').text(response.unAssignedCount || 0);
                    $('#badge-replied').text(response.repliedChatCount || 0);
                    $('#badge-archive').text(response.archiveCount || 0);

                    chatManager.loadWebChats(selectedChannel, chatType, "");
                }
            },
            error: function (xhr, status, error) {
                console.error('Error loading data:', error);
            }
        });
    },
    loadWebChats: function (selectedChannel, chatType = null, query) {
        var data = JSON.stringify({ search: query });
        var url = '/WAMessage/UserChatBox/GetChatList?channel=' + selectedChannel + '&chatType=' + chatType;
        $.ajax({
            type: "POST",
            url: url,
            data: data,
            contentType: "application/json; charset=utf-8",
            dataType: "json",
            //async: true,
            //beforeSend: function () {
            //    showLoader();
            //},
            success: function (response) {
                //{"isOnline":true,"allChats":[]}
                //hideLoader();
                var data = response;
                var chatData = data.allChats;
                const chatContainer = $('#chat-message-template');
                chatContainer.empty(); // Clear existing static content

                const chatMessageContainer = $('#chat-messages');
                //chatMessageContainer.empty(); // Clear existing static content
                chatMessageContainer.html(`
                    <div class="simplebar-content" style="height: calc(100vh - 181px);overflow-y: hidden;background-image: url('https://res.cloudinary.com/dukqjncca/image/upload/v1754569153/bg-pattern-DsXyu8cR_s0psrf.png');background-size: cover;">
                       <button class="navbar-toggler d-xl-none me-3 me-sm-4 text-info float-end" type="button" data-bs-toggle="offcanvas" data-bs-target="#contactsList" aria-controls="contactsList" aria-label="Toggle contacts list">
                <i class="fa-solid fa-bars-staggered"></i>
                      </button>
                    <div class="container text-center" style="margin-top: 20%; background-color: rgba(var(--ar-info-rgb), .15);padding:20px;">
                        <!-- Icon Container -->
                        <div class="d-inline-block p-4 rounded-pill border bg-secondary" style="border-color: #d4dbe1;">
                            <svg xmlns="http://www.w3.org/2000/svg" width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" class="lucide lucide-message-square-lock-icon lucide-message-square-lock">
                            <path d="M19 15v-2a2 2 0 1 0-4 0v2" />
                            <path d="M9 17H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v3.5" />
                            <rect x="13" y="15" width="8" height="5" rx="1" />
                            </svg>
                        </div>
 
                        <!-- Paragraph -->
                        <p class="mt-3 text-success" style=" font-family: cursive;">
                            End-to-end encryption keeps your messages private and secure always
                        </p>
                        </div>
                    </div>
                    `);

                if (chatData.length > 0) {
                    const validChats = chatData.filter(chat => chat.ProfileName && chat.LastUserMessage);

                    if (validChats.length === 0) {
                        chatContainer.html(`<div class="text-center text-muted">No data found</div>`);
                    }
                    else {
                        validChats.forEach(chat => {
                            const initials = (chat.ProfileName || "NA").substring(0, 2).toUpperCase();
                            const lastMsg = chat.LastUserMessage || "No message";
                            const unreadCount = chat.UnReadCount > 0 ? `<span class="badge bg-danger fs-xs lh-1 py-1 px-2">${chat.UnReadCount}</span>` : '';
                            const time = chat.TimePassed || '';
                            const assignedInfo = chat.AssignedTo ? `Chat Assigned to ${chat.AssignedTo}` : '';

                            //<a class="chat-user-item d-flex align-items-center text-decoration-none px-4 py-3" href="#" data-wainboxid="${chat.WAInboxId}" data-profilename="${chat.ProfileName || 'No Name'}" data-sendernumber="${chat.SenderNumber || ''}">
                            const chatHtml = `
                        <a class="chat-user-item d-flex align-items-center text-decoration-none px-4 py-3" href="#"  data-bs-dismiss="offcanvas" data-bs-target=" #contactsList" data-wainboxid="${chat.WAInboxId}" data-profilename="${chat.ProfileName}" data-sendernumber="${chat.SenderNumber}">
                            <div class="d-flex align-items-center justify-content-center position-relative flex-shrink-0 rounded-circle text-info fs-lg fw-semibold my-1" style="width: 48px; height: 48px; background-color: rgba(var(--ar-info-rgb), .15);">
                                ${initials}
                                ${chat.AssignedTo ? `
                                <span class="position-absolute bottom-0 end-0 me-1 info-icon" style="width: .625rem; height: .625rem;">
                                    <i class="fa-solid fa-user-tag"></i>
                                    <span class="info-content">${assignedInfo}</span>
                                </span>` : ''}
                            </div>
                            <div class="d-flex justify-content-between w-100 ps-2 ms-1 my-1">
                                <div class="me-3">
                                    <div class="h6 mb-1 fs-sm">${chat.ProfileName || 'No Name'}</div>
                                    <p class="text-body fs-xs mb-0">${lastMsg}</p>
                                </div>
                                <div class="text-end">
                                    <span class="d-block fs-xs text-body-secondary">${time}</span>
                                    ${unreadCount}
                                </div>
                            </div>
                        </a>`;

                            chatContainer.append(chatHtml);
                        });
                    }
                    // chatContainer.scrollTop(chatContainer[0].scrollHeight);
                    
                }
            },
            error: function (xhr, status, error) {
                //hideLoader();
                console.error('Error loading data:', error);
            }
        });
    },
    loadUserChat: function (waInboxId, profileName, senderNumber, page = 1) {
        this.cache.currentChatId = waInboxId;
        var url = '/WAMessage/UserChatBox/GetUserChatMessages?senderNumber=' + senderNumber + '& page=' + page + '& pageSize=50';
        //var url = '/WAMessage/UserChatBox/GetUserChatMessages?waInboxId=' + waInboxId + '& page=' + page + '& pageSize=50';
        $.ajax({
            method: "GET",
            url: url,
            success: function (response) {
                //currentPage:1
                //messages:[{… }]
                //pageSize:50
                //totalRecords: 0
                if (response && response.messages.length > 0) {

                    chatManager.toggleFooterDiv('show');

                    if (page === 1) {
                        chatManager.renderChatWindow(response.messages, profileName);
                    }
                    else {
                        chatManager.appendChatMessages(response.messages);
                    }

                    chatManager.cache.currentChatPage = page;
                    chatManager.cache.totalChatRecords = response.totalRecords;
                }
            },
            error: function () {
                showNotification('danger', "Something went wrong while loading the chat.Please try refreshing the page.");
            }
        });
    },
    renderChatWindow: function (messages, profileName) {
        const userInfoMap = new Map();

        const userId = 'chat_' + messages[0].waInboxId;
        // Check if date is today
        const now = new Date();
        const receivedDate = new Date(messages[0].receivedDate);
        const isToday = receivedDate.toDateString() === now.toDateString();
        let lastActiveText = "";
        if (isToday) {
            const timeDiff = (now - receivedDate) / (1000 * 60); // in minutes

            if (timeDiff <= 5) {
                lastActiveText = "Active";
            } else {
                lastActiveText = "Today";
            }
        } else {
            lastActiveText = receivedDate.toLocaleString(); // or use a custom format
        }

        userInfoMap.set(userId, {
            initializeChar: profileName?.substring(0, 2).toUpperCase(),
            name: profileName,
            number: messages[0].toNumber,
            //status: "Intervened",
            //intervenedBy: "Saapattu Raman",
            lastActive: lastActiveText,
            //source:0,
            //firstMessage: messages[0].messageText,
            lastMessage: messages[messages.length - 1].messageText,
            lastMessageTime: messages[messages.length - 1].receivedDate
        });
        chatManager.cache.userInfoMap = userInfoMap;

        let html = `
        <div class="navbar p-1 card-header w-100 m-0 px-4">
            <div class="d-flex align-items-center w-100 px-sm-3">
            <button class="navbar-toggler d-xl-none me-3 me-sm-4" type="button" data-bs-toggle="offcanvas" data-bs-target="#contactsList" aria-controls="contactsList" aria-label="Toggle contacts list">
                        <span class="navbar-toggler-icon"></span>
                      </button>
                <div class="d-flex align-items-center justify-content-center position-relative flex-shrink-0 rounded-circle text-info fs-lg fw-semibold my-1" style="width: 48px; height: 48px; background-color: rgba(var(--ar-info-rgb), .15);">
                    ${profileName?.substring(0, 2).toUpperCase()}
                </div>
                <div class="ps-2 ms-1">
                    <div class="h6 mb-0">${profileName}</div>
                    <div class="text-muted small">${messages[0]?.toNumber || ''}</div>
                </div>
                <div class="dropdown ms-auto">
                     <button class="open-user-info btn btn-icon btn-sm btn-outline-secondary border-0 rounded-circle me-n2" type="button" aria-label="Actions" data-bs-toggle="offcanvas" data-bs-target="#userInfoModal" data-userid="${userId}">
                          <i class="ai-dots-vertical fs-4 fw-bold"></i>
                     </button>
                </div>
            </div>
        </div>
        <div class="card-body pb-0 pt-4 simplebar-scrollable-y" data-simplebar="init">
            <div class="simplebar-content" style="height: calc(100vh - 342px); overflow-y: scroll;background-image: url('https://res.cloudinary.com/dukqjncca/image/upload/v1754569153/bg-pattern-DsXyu8cR_s0psrf.png');background-size: cover;">`;

        let lastDate = '';

        messages.forEach(msg => {
            const chatType = msg.chatType;
            const dateObj = new Date(msg.receivedDate);
            const messageDate = dateObj.toLocaleDateString('en-US', {
                year: 'numeric',
                month: 'short',
                day: 'numeric'
            }); // Example: May 27, 2023

            const time = dateObj.toLocaleTimeString('en-IN', {
                hour: '2-digit',
                minute: '2-digit',
                hour12: true
            });

            const content = msg.messageText || '';
            const initials = (msg.profileName || "NA").substring(0, 2).toUpperCase();

            // Insert date separator only if date changes
            if (messageDate !== lastDate) {
                html += `<div class="text-body-secondary text-center mb-4" id="commaonDate">${messageDate}</div>`;
                lastDate = messageDate;
            }

            if (chatType === 'IN') {
                html += `
                <div class="ms-auto mb-3 chat-Content me-3">
                    <div class="d-flex align-items-end  justify-content-end mb-2 m-2 position-relative message-box">
                    <div class="badge bg-primary bg-opacity-10 text-primary fs-xs reply-button-right">
                        <i class="fa-solid fa-reply"></i>
                    </div>
                        <div class="message-box-end bg-info text-white fs-sm" style="width: auto;">${content}</div>
                        <div class="flex-shrink-0 ps-2 ms-1">
                          <img class="rounded-circle" src="/Images/callericon.png" width="48" alt="Avatar">
                        </div>
                    </div>
                    <div class="fs-xs text-body-secondary text-end timeStamp-right"><i class="ai-checks text-primary fs-xl mt-n1 me-1 d-none"></i> <i class="ai-check text-primary fs-xl mt-n1 me-1 d-none"></i> <i class="ai-checks text-info fs-xl mt-n1 me-1"></i> ${time}</div>
                </div>`;
            }
            else {
                html += `
                <div class="mb-3 chat-Content " >
                    <div class="d-flex align-items-end mb-2 gap-2 position-relative message-box">
                        <div class="d-flex align-items-center justify-content-center position-relative flex-shrink-0 rounded-circle text-info fs-lg fw-semibold my-1" style="width: 48px; height: 48px; background-color: rgba(var(--ar-info-rgb), .15);">
                            ${initials}
                        </div>
                        <div class="message-box-start text-dark fs-sm" style=" width: auto;">${content}</div>
                        <div class="badge bg-primary bg-opacity-10 text-primary fs-xs reply-button-left">
                            <i class="fa-solid fa-reply"></i>
                        </div>
                    </div>
                    <div class="fs-xs text-body-secondary text-start timeStamp-left">${time}</div>
                </div>`;
            }
        });

        html += `</div></div>`;
        $('#chat-messages').html(html);

        // Scroll to bottom after rendering
        setTimeout(() => {
            const container = $('#chat-messages .simplebar-content');
            container.scrollTop(container[0].scrollHeight);
        }, 100);
    },

    openUserInfoModel: function () {
        const id = $(this).data('userid');//chat_3
        const data = chatManager.cache.userInfoMap?.get(id);
        //const userId = this.getAttribute('data-userid');
        if (!data) return;
        const numberText = data.number.startsWith('+') ? data.number : '+' + data.number;

        const modal = document.getElementById('userInfoModal');
        modal.querySelector('.offcanvas-title').innerText = data.name + ' Info';
        modal.querySelector('#user-name').innerText = data.name;
        //$('#userInfoModal #name').text(data.name);
        modal.querySelector('#user-number').innerText = numberText;
        modal.querySelector('#initializeChar').innerText = data.initializeChar || data.name?.substring(0, 2).toUpperCase();
        modal.querySelector('#lastActive').innerText = data.lastActive;
        modal.querySelector('#lastMessage').innerText = data.lastMessage;
        modal.querySelector('#lastMessageTime').innerText = data.lastMessageTime;
    },
    assignChatsToAgent: function (agentId, number) {
        $.ajax({
            url: '/WAMessage/UserChatBox/AssignChatToAgent',
            type: 'POST',
            data: {
                agentId: agentId,
                number: number
            },
            success: function (response) {
                if (response.success) {
                    showNotification('success', "Chat assigned successfully.");
                    //  Set selected agent in the dropdown
                    $('#agentDropdown').val(agentId);
                    const modal = document.getElementById('userInfoModal');
                    modal.hide();
                    // Build the banner message
                    //const bannerHtml = `
                    //<div class="alert alert-success alert-dismissible fade show mt-2 mb-3" role="alert">
                    //    <i class="fa fa-user-check me-2"></i>
                    //    This chat has been assigned to <strong>Agent ID: ${agentId}</strong>.
                    //    <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>
                    //</div>`;

                    //// Insert the message at the top of the card-body, after navbar
                    //const $cardBody = $('#chat-messages .card-body');

                    //if ($cardBody.length > 0) {
                    //    // Remove any previous assignment message
                    //    $cardBody.find('.alert.alert-success').remove();
                    //    $cardBody.prepend(bannerHtml);
                    //}


                    // Update chat item UI (in chat list) with assigned icon
                    const chatItem = $(`.chat-user-item[data-sendernumber="${number}"]`);
                    if (chatItem.length > 0) {
                        const initialsDiv = chatItem.find("div.d-flex.align-items-center.justify-content-center");

                        // Prevent duplicate icon
                        initialsDiv.find(".info-icon").remove();

                        // Add the icon HTML
                        const assignedInfo = `Chat Assigned to Agent ID: ${agentId}`;
                        const iconHtml = `
                        <span class="position-absolute bottom-0 end-0 me-1 info-icon" style="width: .625rem; height: .625rem;">
                            <i class="fa-solid fa-user-tag"></i>
                            <span class="info-content">${assignedInfo}</span>
                        </span>`;

                        initialsDiv.append(iconHtml);
                    }

                }
                else {
                    showNotification('danger', response.message || "Assignment failed.");
                }
            },
            error: function (xhr, status, error) {
                showNotification('danger', "Something went wrong during assignment.");
            }
        });
    },

    fetchTemplates: function () {
        fetch('/WAMessage/UserChatBox/GetTemplatesForUser')
            .then(response => response.json())
            .then(data => {
                this.cache.templateList = data; // store full template list 
                this.loadTemplates();
            });
    },
    loadTemplates: function (data = null) {
        const container = document.querySelector('.templateListContainer');
        container.innerHTML = "";// Clear existing

        const list = data || this.cache.templateList;

        list.forEach(t => {
            const isFavIcon = t.isFavorite
                ? '<i class="fa-solid fa-star fs-xl text-warning"></i>'
                : '<i class="fa-regular fa-star fs-xl"></i>';

            const templateHTML = `
                <div class="d-flex  justify-content-between gap-5 border-bottom template-item mx-md-2" data-id="${t.waTemplateId}">
                    <div class="d-flex align-items-center gap-5">
                        <div style=" width: fit-content;">
                           <i class="fa-solid fa-t fs-xl"></i>
                        </div>
                        <div>
                            <h6 class="mb-0 mt-2">${t.waTemplateName}</h6>
                            <p class="truncate">${t.waTemplateText}</p>
                        </div>
                    </div>
                    <div>${isFavIcon}</div>
                </div>
            `;
            container.insertAdjacentHTML('beforeend', templateHTML);
        });

        // Bind click after rendering
        document.querySelectorAll(".template-item").forEach(item => {
            item.addEventListener("click", function () {
                const templateId = this.dataset.id;
                // Find the template from the cached list
                const selectedTemplate = chatManager.cache.templateList.find(t => t.waTemplateId == templateId);
                if (!selectedTemplate) return;

                chatManager.showTemplatePreview(selectedTemplate.waTemplateId, selectedTemplate.waTemplateName, selectedTemplate.waTemplateText);
            });
        });
    },
    filterTemplates: function (keyword) {
        const filtered = this.cache.templateList.filter(t =>
            t.waTemplateName.toLowerCase().includes(keyword)
        );
        this.loadTemplates(filtered);
    },

    showTemplatePreview: function (id, name, text) {
        document.getElementById("SelectTemplate")?.classList.remove("show");
        const previewContainer = document.getElementById("templatePreviewContainer");
        const paramRegex = /{{\d+}}/g;
        const matches = [...new Set(text.match(paramRegex))]; // Unique placeholders like {{1}}, {{2}}

        // Build parameter inputs
        // Build parameter block only if parameters exist
        let paramBlock = '';
        if (matches.length > 0) {
            let paramInputs = '';
            matches.forEach(param => {
                paramInputs += `
                <div class="col-md-4 mb-2">
                    <label class="form-label fw-medium">${param}</label>
                    <input type="text" class="form-control param-input" data-param="${param}" placeholder="value" />
                </div>`;
                    });

                paramBlock = `
                <h6 class="mb-2">Parameters</h6>
                <div class="row" id="templateParameters">
                    ${paramInputs}
                </div>`;
             }

            // Initial preview content
            let previewHTML = `
            <div class="card border shadow-sm p-3 my-2">
               <div class="d-flex align-items-center gap-2 mb-2" style="cursor: pointer;" id="backToTemplateList">
                   <i class="fa fa-arrow-left"></i>
                   <strong class="fs-5">${name}</strong>
               </div>

               ${paramBlock}

                <div class="d-flex gap-2">
                   <i class="fa fa-eye"></i>
                    <h6>Preview</h6>
               </div>
               <div id="templateMessagePreview" class="position-relative border rounded p-3 bg-light" >
                    <!-- WhatsApp Icon at Top-Right -->
               	    <img src="~/images/whatsapp-image.png" >
                    <!-- Preview Text -->
                    <div id="previewText" style="white-space: pre-line;">
                        ${text}
                    </div>
                </div>

                <div class="text-end mt-3">
                    <button class="btn btn-success" title="Complete all fields" id="sendTemplateBtn">Send</button>
                </div>
            </div>`;

        previewContainer.innerHTML = previewHTML;
        const sendButton = document.getElementById("sendTemplateBtn");
        sendButton.disabled = matches.length > 0; // Disable only if parameters are present

        // Handle live input replacement
        const updatePreview = () => {
            let filledText = text;
            let allFilled = true;

            const inputs = document.querySelectorAll('.param-input');
            inputs.forEach(input => {
                const param = input.dataset.param;
                const value = input.value.trim(); // remove spaces

                if (!value) {
                    allFilled = false;
                }

                const regex = new RegExp(param, 'g');
                filledText = filledText.replace(regex, value || param);
            });

            document.getElementById("previewText").innerText = filledText;

            const sendButton = document.getElementById("sendTemplateBtn");
            if (sendButton) {
                sendButton.disabled = !allFilled; // only enable if ALL are filled
            }
        };

        // Bind input events
        document.querySelectorAll('.param-input').forEach(input => {
            input.addEventListener("input", updatePreview);
        });
        // Add back button click handler after DOM is rendered
        document.getElementById("backToTemplateList")?.addEventListener("click", function () {
            document.getElementById("templatePreviewContainer").innerHTML = '';
            document.getElementById("SelectTemplate")?.classList.add("show");
        });
    },


    appendChatMessages: function (messages) {
        const container = $('#chat-messages .simplebar-content');
        let html = '';
        messages.forEach(msg => {
            // Same logic as renderChatWindow but without wrapper HTML
            // build message HTML based on chatType (IN / OUT)
        });

        container.prepend(html); // Prepend for scroll pagination
        chatManager.cache.currentChatPage++;
    },

};