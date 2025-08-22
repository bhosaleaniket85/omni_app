function ClearData() {
    $('#FilterSenderId').val('');
    $('#FilterTemplateName').val('');
    $('#FilterDLTTemplateId').val('');
    $('#FilterTemplateType').val('');
}

function ClearTemplateForm() {
    $('#ddlSenderId').val(null).trigger('change');
    $('#TemplateType').val('');
    $('#TemplateMode').prop('checked', false);
    $('#TemplateName').val('');
    $('#TemplateText').val('');
    $('#DLTTemplateId').val('');
}

/// Validate Excel file extension
function isValidFileFormat(fileName, validFormats) {
    var ext = fileName.split('.').pop().toLowerCase();
    return validFormats.includes(ext);
}

// Load Excel form in modal
$('#bulkTemplate').click(function () {
    var file = $('#uploadfile').prop('files')[0];
    if (!file) {
        $('#bulkUploadContent').html('<br /><div class="alert alert-danger" role="alert">Please select a file.</div>');
        $('#mdlTemplateBulkUploads').modal('show');
        return;
    }

    var fileName = file.name;
    var validFormats = ['xls', 'xlsx'];

    if (!isValidFileFormat(fileName, validFormats)) {
        $('#bulkUploadContent').html('<br /><div class="alert alert-danger" role="alert">This file format is not supported. Try with Excel.</div>');
        $('#mdlTemplateBulkUploads').modal('show');
        return;
    }

    var formData = new FormData();
    formData.append('uploadfile', file);

    $.ajax({
        type: 'POST',
        url: '/SMS/ManageTemplate/LoadExcelData',
        data: formData,
        processData: false,
        contentType: false,
        success: function (response) {
            $('#bulkUploadContent').html(response);
            $('#mdlTemplateBulkUploads').modal('show');
        },
        error: function (xhr, textStatus, errorThrown) {
            console.error(xhr.responseText);
            showNotification('danger', 'Error occurred while loading template data: ' + errorThrown);
        }
    });
});

// Handle form submission inside modal (UploadExcelData)
$(document).on('submit', 'form[action$="UploadExcelData"]', function (e) {
    e.preventDefault();

    var form = this;

    // Set IsOverride hidden value based on checkbox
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
                $('#mdlTemplateBulkUploads').modal('hide');
                showNotification('success', response.message);
                const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                grid.reload();
            } else {
                showNotification('danger', response.message);
            }
        },
        error: function (xhr, textStatus, errorThrown) {
            console.error(xhr.responseText);
            showNotification('danger', 'Error occurred while uploading template data: ' + errorThrown);
        }
    });
});




$('#mdlAddEditTemplate').on('hidden.bs.modal', function () {
    $('#SenderId').val('');
    $('#TemplateName').val('');
    $('#TemplateText').val('');
    $('#DLTTemplateId').val('');
    $('#TemplateMode').val('');
    $('#TemplateType').val('');
    $('#staticBackdropLabel').text('Add Template');
});

$('#addTemplate').click(function () {
    $('#staticBackdropLabel').text('Add Template');
    $('#mdlAddEditTemplate').modal('show');
});
$('#addTemplate').click(function () {
    $('#ddlSenderId').val(null).trigger('change');
    $('#TemplateType').val('');
    $('input[name="TemplateMode"]').prop('checked', false);
    $('#TemplateName').val('');
    $('#TemplateText').val('');
    $('#DLTTemplateId').val('');
    $('#mdlAddEditTemplate').modal('show');
    ClearData();
});
const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterSenderId = document.getElementById('FilterSenderId');
const FilterTemplateName = document.getElementById('FilterTemplateName');
const FilterDLTTemplateId = document.getElementById('FilterDLTTemplateId');
const FilterTemplateType = document.getElementById('FilterTemplateType');
//filter button
btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("SenderId", FilterSenderId.value);
    grid.url.searchParams.set("TemplateName", FilterTemplateName.value);
    grid.url.searchParams.set("DLTTemplateId", FilterDLTTemplateId.value);
    grid.url.searchParams.set("TemplateType", FilterTemplateType.value);
    grid.reload();
})
//filter button
//clear button
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterSenderId.value = "";
    FilterTemplateName.value = "";
    FilterDLTTemplateId.value = "";
    FilterTemplateType.value = "";

    grid.url.searchParams.set("SenderId", FilterSenderId.value);
    grid.url.searchParams.set("TemplateName", FilterTemplateName.value);
    grid.url.searchParams.set("DLTTemplateId", FilterDLTTemplateId.value);
    grid.url.searchParams.set("TemplateType", FilterTemplateType.value);
    grid.reload();
});

function OnEditActionClicked(id) {
    var PlaceHolderElement = $('#dvAddEditTemplate');
    $('#staticBackdropLabel').text('Edit Template');
    var url = '/SMS/ManageTemplate/GetTemplateId';
    PlaceHolderElement.empty();
    let formData = {
        UserTemplateId: id,
    };
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        $('#dvAddEditTemplate').html(data);
        $('#mdlAddEditTemplate').modal('show')
    });
}
function OnDeleteActionClicked(id) {
    Swal.fire({
        title: 'Are you sure?',
        text: "Do you want to delete this template?",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Confirm'
    }).then((result) => {
        if (result.isConfirmed) {
            DeleteTemplate(id);
        }
    });
}
function DeleteTemplate(id) {
    var url = '/SMS/ManageTemplate/DeleteTemplate';
    let formData = {
        UserTemplateId: id
    };
    $.post(url, formData, function (data, status) {
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        grid.reload();
        showNotification('success', data.message);
    });
    return false;
}


$(document).on('submit', 'form[action$="AddOrEditTemplate"]', function (event) {
    event.preventDefault();

    var form = $(this);
    var url = form.attr('action');
    var formData = form.serialize();


    $.post(url, formData, function (response) {
        if (response.success) {
            $('#mdlAddEditTemplate').modal('hide');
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