// Function to validate Excel file extension
function isValidFileFormat(fileName, validFormats) {
    var ext = fileName.split('.').pop().toLowerCase();
    return validFormats.includes(ext);
}

// Load Excel file and fetch form
$('#bulkSenderId').click(function () {
    var file = $('#uploadfile').prop('files')[0];

    if (!file) {
        $('#bulkUploadContent').html('<br /><div class="alert alert-danger" role="alert">Please select a file.</div>');
        $('#mdlSenderIdBulkUploads').modal('show');
        return;
    }

    var fileName = file.name;
    var validFormats = ['xls', 'xlsx'];

    if (!isValidFileFormat(fileName, validFormats)) {
        $('#bulkUploadContent').html('<br /><div class="alert alert-danger" role="alert">This file format is not supported. Try with Excel.</div>');
        $('#mdlSenderIdBulkUploads').modal('show');
        return;
    }

    var formData = new FormData();
    formData.append('uploadfile', file);

    $.ajax({
        type: 'POST',
        url: '/SMS/ManageSenderId/LoadExcelData',
        data: formData,
        processData: false,
        contentType: false,
        success: function (response) {
            $('#bulkUploadContent').html(response);
            $('#mdlSenderIdBulkUploads').modal('show');
        },
        error: function (xhr, textStatus, errorThrown) {
            console.error(xhr.responseText);
            showNotification('danger', 'Error occurred while uploading data: ' + errorThrown);
        }
    });
});

// Handle form submission inside modal
$(document).on('submit', 'form[action$="UploadExcelData"]', function (e) {
    e.preventDefault();

    var form = this;

    // Set the IsOverride value based on the checkbox
    var isChecked = $('#overwriteRecordsCheckbox').is(':checked');
    $('#overwriteRecordsValue').val(isChecked);

    var formData = new FormData(form);

    $.ajax({
        type: 'POST',
        url: form.action,
        data: formData,
        processData: false,
        contentType: false,
        success: function (response) {
            if (response.success) {
                $('#mdlSenderIdBulkUploads').modal('hide');
                showNotification('success', response.message);
                const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                grid.reload();
            } else {
                showNotification('danger', response.message);
            }
        },
        error: function () {
            showNotification('danger', 'Something went wrong while uploading sender IDs.');
        }
    });
});

//Upload data end


$('#mdlAddEditSenderId').on('hidden.bs.modal', function () {
    // Clear form fields
    $('#SenderId').val('');
    $('#Purpose').val('');
    $('#EntityId').val('');
    $('#SenderIdType').val('');
    // Set the modal title to default
    $('#staticBackdropLabel').text('Add SenderId');
});

$('#addSenderId').click(function () {
    // Set the modal title to Add SenderId
    $('#staticBackdropLabel').text('Add SenderId');
    $('#mdlAddEditSenderId').modal('show');
});
$('#mdlAddEditSenderId').on('hidden.bs.modal', function () {
    ClearData();
    $('#staticBackdropLabel').text('Add SenderId');
});

// Handler for adding a SenderId
$('#addSenderId').click(function () {
    ClearData();
    $('#staticBackdropLabel').text('Add SenderId');
    $('#mdlAddEditSenderId').modal('show');
});
const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterSenderId = document.getElementById('FilterSenderId');
const FilterEntityId = document.getElementById('FilterEntityId');
const FilterSenderIdType = document.getElementById('FilterSenderIdType');
//filter button

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("SenderId", FilterSenderId.value);
    grid.url.searchParams.set("EntityId", FilterEntityId.value);
    grid.url.searchParams.set("SenderIdType", FilterSenderIdType.value);
    grid.reload();
})
//filter button

//clear button
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterSenderId.value = "";
    FilterEntityId.value = "";
    FilterSenderIdType.value = "";

    grid.url.searchParams.set("SenderId", FilterSenderId.value);
    grid.url.searchParams.set("EntityId", FilterEntityId.value);
    grid.url.searchParams.set("SenderIdType", FilterSenderIdType.value);
    grid.reload();
});
//clear button
function OnEditActionClicked(id) {
    $('#staticBackdropLabel').text('Edit SenderId');
    let formData = { SenderUserId: id };
    const url = '/SMS/ManageSenderId/GetSenderId';

    $.get(url, formData, function (data) {
        $('#dvAddEditSenderId').html(data);
        $('#mdlAddEditSenderId').modal('show');
    });
}
function OnDeleteActionClicked(id) {
    Swal.fire({
        title: 'Are you sure?',
        text: "Do you want to delete this senderId?",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Confirm'
    }).then((result) => {
        if (result.isConfirmed) {
            DeleteSenderId(id);
        }
    });
}

function DeleteSenderId(id) {
    const url = '/SMS/ManageSenderId/DeleteSenderId';
    let formData = {
        SenderUserId: id
    };

    $.post(url, formData, function (data) {
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        grid.reload();
        showNotification('success', data.message)
    }).fail(function (error) {
        alert("Error: " + error);
    });
}
function ClearData() {
    $('#SenderId').val('');
    $('#Purpose').val(''); // Add # symbol to select the element by ID
    $('#EntityId').val('');
    $('#SenderIdType').val('');
}

//AddEditSenderId
$(document).ready(function () {
    $('#senderIdForm').submit(function (e) {
        var senderIdValue = $('#SenderId').val();
        if (senderIdValue.length < 4) {
            $('#senderIdError').show();
            $('[data-valmsg-for="SenderId"]').hide();
        } else {
            $('#senderIdError').hide();
        }

        var entityIdValue = $('#EntityId').val();
        if (isNaN(entityIdValue) || entityIdValue.length < 8) {
            if (isNaN(entityIdValue)) {
                $('#entityIdError').text('Please enter only numeric characters.').show();
            } else {
                $('#entityIdError').text('Must be entered minimum 8 digit value.').show();
            }
            $('[data-valmsg-for="EntityId"]').hide();
        } else {
            $('#entityIdError').hide();
        }
    });

    $('#EntityId').on('input', function () {
        var entityIdValue = $(this).val();
        if (isNaN(entityIdValue) || entityIdValue.length < 8) {
            if (isNaN(entityIdValue)) {
                $('#entityIdError').text('Please enter only numeric characters.').show();
            } else {
                $('#entityIdError').text('Must be entered minimum 8 digit value.').show();
            }
            $('[data-valmsg-for="EntityId"]').hide();
        } else {
            $('#entityIdError').hide();
            $('[data-valmsg-for="EntityId"]').show();
        }
    });

    $('#SenderId').on('input', function () {
        var senderIdValue = $(this).val();
        if (senderIdValue.length < 3) {
            $('#senderIdError').show();
            $('[data-valmsg-for="SenderId"]').hide();
        } else {
            $('#senderIdError').hide();
            $('[data-valmsg-for="SenderId"]').show();
        }
    });
});


$(document).on('submit', 'form[action$="AddOrEditSenderId"]', function (event) {
    event.preventDefault();

    var form = $(this);
    var url = form.attr('action');
    var formData = form.serialize();


    $.post(url, formData, function (response) {
        if (response.success) {
            $('#mdlAddEditSenderId').modal('hide');
            form.trigger('reset');
            showNotification('success', response.message);
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            grid.reload();
        } else {
            showNotification('danger', response.message);
        }
    }).fail(function (error) {
        alert('Error: ' + error.responseText);
    });
});
//AddEditSenderId
