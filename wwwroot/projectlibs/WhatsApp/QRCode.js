document.addEventListener("DOMContentLoaded", function () {
    qRCodeManager.init();
});

const qRCodeManager = {
    init: function () {
        debugger;
        this.bindEvents();
    },

    bindEvents: function () {
        document.getElementById('btnAddQRCode')?.addEventListener('click', this.openAddModal);
        document.getElementById('btnFilter')?.addEventListener('click', this.applyFilter);
        document.getElementById('btnClear')?.addEventListener('click', this.clearFilter);
        document.querySelectorAll('.download-qr').forEach(btn => {
            btn.addEventListener('click', this.downloadQRCode);
        });
    },

    openAddModal: function () {
        fetch('/WAMessage/WAQRCodes/GetQRCode?id=0')
            .then(res => res.text())
            .then(html => {
                document.getElementById('dvAddEditQRCode').innerHTML = html;
                new bootstrap.Modal(document.getElementById('mdlAddEditQRCode')).show();
                qRCodeManager.bindFormSubmit();
            });
    },

    editQRCode: function (id) {
        fetch(`/WAMessage/WAQRCodes/GetQRCode?id=${id}`)
            .then(res => res.text())
            .then(html => {
                document.getElementById('dvAddEditQRCode').innerHTML = html;
                new bootstrap.Modal(document.getElementById('mdlAddEditQRCode')).show();
                qRCodeManager.bindFormSubmit();
            });
    },

    deleteQRCode: function (id) {
        Swal.fire({
            title: 'Are you sure?',
            text: 'Do you want to delete this QRCode?',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#d33',
            cancelButtonColor: '#3085d6',
            confirmButtonText: 'Yes, delete it!',
            cancelButtonText: 'Cancel'
        }).then((result) => {
            if (result.isConfirmed) {
                fetch('/WAMessage/WAQRCodes/DeleteQRCode', {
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
            const formData = new URLSearchParams(new FormData(form)).toString();
            fetch('/WAMessage/WAQRCodes/AddOrEditQRCode', {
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
                        bootstrap.Modal.getInstance(document.getElementById('mdlAddEditQRCode')).hide();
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
        grid.url.searchParams.set("message", document.getElementById('filterMessage')?.value.trim() || "");
        grid.reload();
    },

    clearFilter: function () {
        document.getElementById('filterMessage').value = "";
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        grid.url.searchParams.set("message", "");
        grid.reload();
    },
};

function OnEditQRCodeClicked(id) {
    qRCodeManager.editQRCode(id);
}

function OnDeleteQRCodeClicked(id) {
    qRCodeManager.deleteQRCode(id);
}
