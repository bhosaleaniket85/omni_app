document.addEventListener("DOMContentLoaded", function () {
    whatsappContactsManager.init();
});

const whatsappContactsManager = {
    init: function () {
        this.bindEvents();
    },

    bindEvents: function () {
        document.getElementById('btnAddContact')?.addEventListener('click', this.openAddModal);
        document.getElementById('btnFilter')?.addEventListener('click', this.applyFilter);
        document.getElementById('btnClear')?.addEventListener('click', this.clearFilter);
    },
    bindDynamicEvents: function () {
        document.getElementById('txtCellNumber')?.addEventListener('change', this.checkDuplicateNumber);
        document.getElementById('txtEmailId')?.addEventListener('change', this.checkDuplicateEmail);
    },

    openAddModal: function () {
        fetch('/WAMessage/WAContact/GetContact?id=0')
            .then(res => res.text())
            .then(html => {
                document.getElementById('dvAddEditContact').innerHTML = html;
                new bootstrap.Modal(document.getElementById('mdlAddEditContact')).show();
                whatsappContactsManager.bindFormSubmit();
                whatsappContactsManager.bindDynamicEvents();
            });
    },

    editContact: function (id) {
        fetch(`/WAMessage/WAContact/GetContact?id=${id}`)
            .then(res => res.text())
            .then(html => {
                document.getElementById('dvAddEditContact').innerHTML = html;
                new bootstrap.Modal(document.getElementById('mdlAddEditContact')).show();
                whatsappContactsManager.bindFormSubmit();
                whatsappContactsManager.bindDynamicEvents();
            });
    },

    deleteContact: function (id) {
        Swal.fire({
            title: 'Are you sure?',
            text: 'Do you want to delete this contact?',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#d33',
            cancelButtonColor: '#3085d6',
            confirmButtonText: 'Yes, delete it!',
            cancelButtonText: 'Cancel'
        }).then((result) => {
            if (result.isConfirmed) {
                fetch('/WAMessage/WAContact/DeleteContact', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
                    body: `id=${id}`
                })
                    .then(res => res.json())
                    .then(res => {
                        showNotification(
                            res.success ? 'success' : 'danger',
                            res.message
                        );
                        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                        grid.reload();
                    })
                    .catch(err => {
                        showNotification('danger', 'Delete failed: ' + err);
                    });
            }
        });
    },

    bindFormSubmit: function () {
        debugger;
        const form = document.getElementById('AddOrEditForm');
        if (!form) return;

        form.addEventListener('submit', async function (e) {
            e.preventDefault();

            const id = document.getElementById('WAContactId')?.value || 0;
            const number = document.getElementById('txtCellNumber')?.value.trim();
            const email = document.getElementById('txtEmailId')?.value.trim();

            // Check duplicate number excluding current record
            const numberRes = await fetch(`/WAMessage/WAContact/IsDuplicateContact?field=CellNumber&value=${encodeURIComponent(number)}&excludeId=${id}`);
            const numberCheck = await numberRes.json();
            if (numberCheck.exists) {
                showNotification('danger', 'This mobile number already exists!');
                document.getElementById('txtCellNumber').focus();
                return;
            }

            // Check duplicate email excluding current record
            const emailRes = await fetch(`/WAMessage/WAContact/IsDuplicateContact?field=EmailId&value=${encodeURIComponent(email)}&excludeId=${id}`);
            const emailCheck = await emailRes.json();
            if (emailCheck.exists) {
                showNotification('danger', 'This email ID already exists!');
                document.getElementById('txtEmailId').focus();
                return;
            }

            // Submit if no duplicates
            const formData = new URLSearchParams(new FormData(form)).toString();

            fetch('/WAMessage/WAContact/AddOrEditContact', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded'
                },
                body: formData
            })
                .then(res => res.json())
                .then(res => {
                    if (res.success) {
                        showNotification('success', res.message);
                        bootstrap.Modal.getInstance(document.getElementById('mdlAddEditContact')).hide();
                        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                        grid.reload();
                    } else {
                        showNotification('danger', res.message);
                    }
                });
        }, { once: true });
    },
    applyFilter: function () {
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        grid.url.searchParams.set("number", document.getElementById('filterMobile')?.value.trim() || "");
        grid.url.searchParams.set("name", document.getElementById('filterName')?.value.trim() || "");
        grid.reload();
    },

    clearFilter: function () {
        document.getElementById('filterMobile').value = "";
        document.getElementById('filterName').value = "";
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        grid.url.searchParams.set("number", "");
        grid.url.searchParams.set("name", "");
        grid.reload();
    },
    checkDuplicateNumber: function () {
        const numberInput = document.getElementById('txtCellNumber');
        const idInput = document.getElementById('WAContactId');

        if (!numberInput || !idInput) return;

        const number = numberInput.value.trim();
        const id = parseInt(idInput.value || "0");

        if (!number) return;

        fetch(`/WAMessage/WAContact/IsDuplicateContact?field=CellNumber&value=${encodeURIComponent(number)}&excludeId=${id}`)
            .then(res => res.json())
            .then(res => {
                if (res.exists) {
                    showNotification('danger', 'This mobile number already exists!');
                    numberInput.value = ""; 
                    numberInput.focus();    
                }
            });
    },


    checkDuplicateEmail: function () {
        const emailInput = document.getElementById('txtEmailId');
        const idInput = document.getElementById('WAContactId');

        if (!emailInput || !idInput) return;

        const email = emailInput.value.trim();
        const id = parseInt(idInput.value || "0");

        if (!email) return;

        fetch(`/WAMessage/WAContact/IsDuplicateContact?field=EmailId&value=${encodeURIComponent(email)}&excludeId=${id}`)
            .then(res => res.json())
            .then(res => {
                if (res.exists) {
                    showNotification('danger', 'This email ID already exists!');
                    emailInput.value = "";  
                    emailInput.focus();     
                }
            });
    }

};

// Expose only what’s needed globally
function OnEditContactClicked(id) {
    whatsappContactsManager.editContact(id);
}

function OnDeleteContactClicked(id) {
    whatsappContactsManager.deleteContact(id);
}
