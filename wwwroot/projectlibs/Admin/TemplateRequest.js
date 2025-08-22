$(document).on('click', '#btnSmsTemplateFilter', function () {
    const grid = new MvcGrid(document.querySelector("#SmsTemplateGrid .mvc-grid"));

    grid.url.searchParams.set("Status", $('#FilterSmsTemplateStatus').val());
    grid.url.searchParams.set("TemplateName", $('#FilterSmsTemplateName').val());
    grid.url.searchParams.set("UserName", $('#FilterSmsTemplateUserName').val());
    grid.url.searchParams.set("TemplateType", $('#FilterSmsTemplateType').val());

    grid.reload();
});

$(document).on('click', '#btnSmsTemplateClear', function () {
    $('#FilterSmsTemplateName').val('');
    $('#FilterSmsTemplateUserName').val('');
    $('#FilterSmsTemplateStatus').val('');
    $('#FilterSmsTemplateType').val('');

    const grid = new MvcGrid(document.querySelector("#SmsTemplateGrid .mvc-grid"));

    grid.url.searchParams.set("Status", '');
    grid.url.searchParams.set("TemplateName", '');
    grid.url.searchParams.set("UserName", '');
    grid.url.searchParams.set("TemplateType", '');

    grid.reload();
});


//filter button

//delete start
function OnSmsTemplateDeleteActionClicked(id) {
    Swal.fire({
        title: 'Are you sure?',
        text: " you want to delete this Template requests ",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Confirm'
    }).then((result) => {
        if (result.isConfirmed) {
            DeleteSmsTemplateAllUserTemplate(id);
        }
    });
}

function DeleteSmsTemplateAllUserTemplate(id) {
    var url = '/Admin/UserTemplateRequest/DeleteAllUserTemplate';
    let formData = {
        UserTemplateId: id
    };

    $.post(url, formData, function (data, status) {
        showNotification('success', data.message);
        const grid = new MvcGrid(document.querySelector("#SmsTemplateGrid .mvc-grid"));
        grid.reload();
        //location.reload(true);

    });

    return false;
}
//delete end

//status change part
function OnSmsTemplateChangeStatus(userTemplateId, Status) {
    Swal.fire({
        title: 'Are you sure?',
        text: "Want to change the status?",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Confirm'
    }).then((result) => {
        if (result.isConfirmed) {
            SmsTemplateChangeStatus(userTemplateId, Status);
        }
    });
}
function SmsTemplateChangeStatus(userTemplateId, Status) {
    var url = '/Admin/UserTemplateRequest/ChangeStatus';
    let formData = {
        userTemplateId: userTemplateId,
        statusToUpdate: Status
    };

    $.post(url, formData, function (data, status) {
        showNotification('success', data.message);
        const grid = new MvcGrid(document.querySelector("#SmsTemplateGrid .mvc-grid"));
        grid.reload();
        //location.reload(true);
    });
    return false;
}

function OnSMSTemplateEditActionClicked(id) {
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
        $('#mdlAddEditTemplate').modal('show');
    });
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
            const grid = new MvcGrid(document.querySelector("#SmsTemplateGrid .mvc-grid"));
            grid.reload();
        } else {
            showNotification('danger', response.message);
        }
    }).fail(function (error) {
        alert('Error: ' + error.responseText);
    });
});



$(document).ready(function () {
    $(".select2").select2({ placeholder: 'Select SenderId' });
    $('#myForm').submit(function (event) {
        var templateModeSelected = $('input[name="TemplateMode"]:checked').length > 0;
        if (!templateModeSelected) {
            $('#templateModeError').text('Please select a Template Mode.').show();
            event.preventDefault();
        }
    });

    $('#DLTTemplateId').on('input', function () {
        var dltTemplateIdValue = $(this).val();
        if (isNaN(dltTemplateIdValue)) {
            $('#dltTemplateIdError').text('Please enter only numeric characters.').show();
        } else {
            $('#dltTemplateIdError').hide();
        }
    });
    $('.template-mode-radio').change(function () {
        if ($('input[name="TemplateMode"]:checked').length > 0) {
            $('#templateModeError').hide();
        }
    });
});

function insertAtCursor(text) {
    const textarea = document.querySelector('textarea');
    if (document.selection) {  // For Internet Explorer
        textarea.focus();
        const sel = document.selection.createRange();
        sel.text = text;
    } else if (textarea.selectionStart || textarea.selectionStart === 0) {  // For modern browsers
        const startPos = textarea.selectionStart;
        const endPos = textarea.selectionEnd;

        textarea.value = textarea.value.substring(0, startPos) + text + textarea.value.substring(endPos, textarea.value.length);
        textarea.setSelectionRange(startPos + text.length, startPos + text.length);
    } else {  // For other browsers
        textarea.value += text;
    }
}

