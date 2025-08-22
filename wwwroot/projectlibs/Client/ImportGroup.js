document.addEventListener("DOMContentLoaded", function () {
    // Tab behavior
    $('#myTab a').on('click', function (e) {
        e.preventDefault();
        $(this).tab('show');
    });
    $('#myTab li:first-child a').tab('show');

    // Get groupId from query string or fallback
    const queryGroupId = getQueryParam("groupId");

    if (queryGroupId) {
        $('#GroupId').val(queryGroupId);
        $('#hiddenGroupId').val(queryGroupId);
        getGroupNameList(queryGroupId);
    } else {
        const hiddenGroupId = $('#hiddenGroupId').val();
        if (hiddenGroupId) {
            $('#GroupId').val(hiddenGroupId);
            getGroupNameList(hiddenGroupId);
        }
    }

    window.SaveContacts = function () {
        var selectedGroupId = document.getElementById('GroupId').value;
        document.getElementById('hiddenGroupId').value = selectedGroupId;
    };

    // Bulk Import: Mapping logic with backend header fetching
    const fileInput = document.getElementById("file");
    const mappingModal = new bootstrap.Modal(document.getElementById('headerMappingModal'));

    document.getElementById("startMappingBtn").addEventListener("click", function () {
        const file = fileInput.files[0];
        if (!file) {
            showNotification('danger','Please select a file before proceeding.');
            return;
        }

        // Validate file extension
        const fileName = file.name.toLowerCase();
        const allowedExtensions = ['.csv', '.xls', '.xlsx'];
        const isValidFile = allowedExtensions.some(ext => fileName.endsWith(ext));

        if (!isValidFile) {
            showNotification('danger','Please select a valid CSV, XLS, or XLSX file.');
            return;
        }

        // Show loading state
        const btn = this;
        const originalText = btn.innerHTML;
        btn.innerHTML = '<i class="fa fa-spinner fa-spin me-2"></i>Processing...';
        btn.disabled = true;

        // Create FormData to send file to backend
        const formData = new FormData();
        formData.append('file', file);

        // Call backend to get headers
        fetch('/Client/ImportGroup/GetFileHeaders', {
            method: 'POST',
            body: formData
        })
            .then(response => response.json())
            .then(data => {
                if (data.success) {
                    populateDropdowns(data.headers);
                    mappingModal.show();
                } else {
                    showNotification('danger', data.message || 'Error processing file');
                }
            })
            .catch(error => {
                console.error('Error:', error);
                showNotification('danger', 'Error processing file. Please try again.');
                alert();
            })
            .finally(() => {
                // Reset button state
                btn.innerHTML = originalText;
                btn.disabled = false;
            });
    });
    // Helper function to populate dropdowns
    function populateDropdowns(headers) {
        const selects = ['mobileColumn', 'nameColumn', 'emailColumn'];

        selects.forEach(selectId => {
            const select = document.getElementById(selectId);
            select.innerHTML = '<option value="">-- Select Column --</option>';

            headers.forEach((header, index) => {
                const opt = document.createElement("option");
                opt.value = index;
                opt.text = header || `Column ${index + 1}`;

                // Auto-select based on common header names
                const headerLower = header.toLowerCase();
                if (selectId === 'mobileColumn' && (
                    headerLower.includes('mobile') ||
                    headerLower.includes('phone') ||
                    headerLower.includes('cell') ||
                    headerLower.includes('number')
                )) {
                    opt.selected = true;
                } else if (selectId === 'nameColumn' && headerLower.includes('name')) {
                    opt.selected = true;
                } else if (selectId === 'emailColumn' && headerLower.includes('email')) {
                    opt.selected = true;
                }

                select.appendChild(opt);
            });
        });
    }

    document.getElementById("confirmMapping").addEventListener("click", function () {
        const form = document.getElementById("myform");
        const mobileCol = document.getElementById("mobileColumn").value;
        const nameCol = document.getElementById("nameColumn").value;
        const emailCol = document.getElementById("emailColumn").value;

        // Validate that at least mobile column is selected
        if (!mobileCol) {
            showNotification('danger', 'Please select a column for Mobile Number (required).');
            return;
        }

        // Remove old hidden inputs
        ['mobileColIndex', 'nameColIndex', 'emailColIndex'].forEach(id => {
            const el = document.getElementById(id);
            if (el) el.remove();
        });

        // Add new hidden inputs
        form.insertAdjacentHTML('beforeend', `
            <input type="hidden" id="mobileColIndex" name="MobileColIndex" value="${mobileCol}" />
            <input type="hidden" id="nameColIndex" name="NameColIndex" value="${nameCol || -1}" />
            <input type="hidden" id="emailColIndex" name="EmailColIndex" value="${emailCol || -1}" />
        `);

        mappingModal.hide();

        // Trigger save and submit form
        SaveContacts();
        form.submit();
    });
});

function getQueryParam(param) {
    const urlParams = new URLSearchParams(window.location.search);
    return urlParams.get(param);
}

function getGroupNameList(groupId) {
    document.getElementById('hiddenGroupId').value = groupId;
    $("#hiddenGroupId").val(groupId);
    if (groupId > 0 && groupId != '0') {
        $('#cardbody').show();
        $('#addContact').show();
        $('#addImport').show();
        $('#divCellNumber').show();
        $("#divEmailId").show();
        $("#divName").show();
        $("#btnSave").show();
    } else {
        $('#cardbody').hide();
        $('#addContact').hide();
        $('#addImport').hide();
        $("#divCellNumber").hide();
        $("#divEmailId").hide();
        $("#divName").hide();
        $("#btnSave").hide();
    }
}