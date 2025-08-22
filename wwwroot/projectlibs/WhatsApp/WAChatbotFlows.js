// Initialize chatbot flow manager on page load
document.addEventListener("DOMContentLoaded", function () {
    waChatbotFlowsManager.init();
});

const waChatbotFlowsManager = {
    // Initialize event bindings
    init: function () {
        this.bindEvents();
    },
    // Bind static button events
    bindEvents: function () {
        document.getElementById("btnAddFlow")?.addEventListener("click", this.openAddModal);
        document.getElementById("btnFilter")?.addEventListener("click", this.applyFilter);
        document.getElementById("btnClear")?.addEventListener("click", this.clearFilter);
    },
    // Bind events for dynamically loaded inputs
    bindDynamicEvents: function () {
        debugger;
        document.getElementById('txtBotName')?.addEventListener('change', this.checkDuplicateBotName);
    },
    // Handle form submission for Add/Edit flow
    bindFormSubmit: function () {
        debugger;
        const form = document.getElementById("AddOrEditForm");
        if (!form) return;

        form.addEventListener("submit", function (e) {
            e.preventDefault();
            // Set Status = 0 if switch is off
            if (!document.getElementById("statusSwitch").checked) {
                const hidden = document.createElement("input");
                hidden.type = "hidden";
                hidden.name = "Status";
                hidden.value = "0";
                form.appendChild(hidden);
            }

            const formData = new URLSearchParams(new FormData(form)).toString();
            // Submit form data
            fetch('/WAMessage/WAChatbotFlow/AddOrEditFlow', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded'
                },
                body: formData
            })
                .then(res => res.json())
                .then(res => {
                    // Show result message
                    showNotification(res.success ? 'success' : 'danger', res.message);
                    if (res.success) {
                        // Close modal and reload grid
                        bootstrap.Modal.getInstance(document.getElementById('mdlAddEditFlow')).hide();
                        waChatbotFlowsManager.reloadGrid();
                    }
                });
        }, { once: true }); // Prevent multiple submissions
    },
    // Open modal for adding new flow
    openAddModal: function () {
        fetch('/WAMessage/WAChatbotFlow/GetFlow?id=0')
            .then(res => res.text())
            .then(html => {
                document.getElementById('dvAddEditFlow').innerHTML = html;
                new bootstrap.Modal(document.getElementById('mdlAddEditFlow')).show();
                waChatbotFlowsManager.bindFormSubmit();
                waChatbotFlowsManager.bindDynamicEvents(); // ✅ ADD THIS LINE

            });
    },
    // Open modal for editing flow
    editFlow: function (id) {
        fetch(`/WAMessage/WAChatbotFlow/GetFlow?id=${id}`)
            .then(res => res.text())
            .then(html => {
                document.getElementById('dvAddEditFlow').innerHTML = html;
                new bootstrap.Modal(document.getElementById('mdlAddEditFlow')).show();
                waChatbotFlowsManager.bindFormSubmit();
                waChatbotFlowsManager.bindDynamicEvents(); // ✅ ADD THIS LINE

            });
    },
    // Confirm and delete flow
    deleteFlow: function (id) {
        Swal.fire({
            title: 'Are you sure?',
            text: 'Do you want to delete this flow?',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#d33',
            cancelButtonColor: '#3085d6',
            confirmButtonText: 'Yes, delete it!',
            cancelButtonText: 'Cancel'
        }).then((result) => {
            if (result.isConfirmed) {
                fetch('/WAMessage/WAChatbotFlow/DeleteFlow', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
                    body: `id=${id}`
                })
                    .then(res => res.json())
                    .then(res => {
                        showNotification(res.success ? 'success' : 'danger', res.message);
                        waChatbotFlowsManager.reloadGrid();
                    });
            }
        });
    },
    // Apply filter to grid
    applyFilter: function () {
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        grid.url.searchParams.set("name", document.getElementById('filterName')?.value.trim() || "");
        grid.url.searchParams.set("number", document.getElementById('filterMobile')?.value.trim() || "");
        grid.reload();
    },
    // Clear filter inputs and reload grid
    clearFilter: function () {
        document.getElementById('filterMobile').value = "";
        document.getElementById('filterName').value = "";
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        grid.url.searchParams.set("name", "");
        grid.url.searchParams.set("number", "");
        grid.reload();
    },
    // Reload grid data
    reloadGrid: function () {
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        grid.reload();
    },
    // Check if bot name already exists
    checkDuplicateBotName: function () {
        debugger;
        const nameInput = document.getElementById('txtBotName');
        const idInput = document.getElementById('WAChatbotFlowId');

        if (!nameInput || !idInput) return;

        const botName = nameInput.value.trim();
        const id = parseInt(idInput.value || "0");

        if (!botName) return;

        fetch(`/WAMessage/WAChatbotFlow/IsDuplicateFlow?field=BotName&value=${encodeURIComponent(botName)}&excludeId=${id}`)
            .then(res => res.json())
            .then(res => {
                if (res.exists) {
                    showNotification('danger', 'This bot name already exists!');
                    nameInput.value = "";
                    nameInput.focus();
                }
            });
    }
};

// Global access for edit/delete
// Called when Edit button is clicked in grid
function OnEditFlowClicked(id) {
    waChatbotFlowsManager.editFlow(id);
}
// Called when Delete button is clicked in grid
function OnDeleteFlowClicked(id) {
    waChatbotFlowsManager.deleteFlow(id);
}
// Show alert notification
function showNotification(type, message) {
    const container = document.getElementById('notificationContainer');
    const alert = document.createElement('div');
    alert.className = `alert alert-${type} alert-dismissible fade show`;
    alert.innerHTML = `${message}<button type="button" class="btn-close" data-bs-dismiss="alert"></button>`;
    container.appendChild(alert);
    setTimeout(() => alert.remove(), 5000);
}
// Toggle chatbot flow status (active/inactive)
    function OnStatusToggle(flowId, isChecked) {
        const status = isChecked ? 1 : 0;
    $.ajax({
        url: '/WAMessage/WAChatbotFlow/UpdateFlowStatus', 
    method: 'POST',
    data: {id: flowId, status: status },
    success: function (response) {
                if (response.success) {
        toastr.success("Status updated successfully.");
                } else {
        toastr.error(response.message || "Error updating status.");
                }
            },
    error: function () {
        toastr.error("Unexpected error occurred.");
            }
        });
    }

   


