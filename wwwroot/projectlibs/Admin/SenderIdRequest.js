$(document).on('click', '#btnSenderIdFilter', function () {
    const grid = new MvcGrid(document.querySelector("#SenderIdGrid .mvc-grid"));

    grid.url.searchParams.set("Status", $('#FilterSenderIdStatus').val());
    grid.url.searchParams.set("SenderId", $('#FilterSenderId').val());
    grid.url.searchParams.set("UserName", $('#FilterSenderIdUserName').val());
    grid.url.searchParams.set("SenderIdType", $('#FilterSenderIdType').val());

    grid.reload();
});

$(document).on('click', '#btnSenderIdClear', function () {
    $('#FilterSenderId').val('');
    $('#FilterSenderIdUserName').val('');
    $('#FilterSenderIdStatus').val('');
    $('#FilterSenderIdType').val('');

    const grid = new MvcGrid(document.querySelector("#SenderIdGrid .mvc-grid"));

    grid.url.searchParams.set("Status", '');
    grid.url.searchParams.set("SenderId", '');
    grid.url.searchParams.set("UserName", '');
    grid.url.searchParams.set("SenderIdType", '');

    grid.reload();
});

//filter button

//delete part start
function OnSenderIdDeleteActionClicked(id) {
    Swal.fire({
        title: 'Are you sure?',
        text: " you want to delete this senderId requests ",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Confirm'
    }).then((result) => {
        if (result.isConfirmed) {
            DeleteAllSenderIdUserSenderId(id);
        }
    });
}
function DeleteAllSenderIdUserSenderId(id) {
    var url = '/Admin/UserSenderIdRequest/DeleteAllUserSenderId';
    let formData = {
        senderUserId: id
    };

    $.post(url, formData, function (data, status) {
        showNotification('success', data.message);
        const grid = new MvcGrid(document.querySelector("#SenderIdGrid .mvc-grid"));
         grid.reload();
        //location.reload(true);

    });

    return false;
}
//delete part end

//status change part
function OnSenderIdChangeStatus(senderUserid, Status) {
    Swal.fire({
        title: 'Are you sure?',
        text: "Want to change the status!",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Confirm'
    }).then((result) => {
        if (result.isConfirmed) {
            SenderIdChangeStatus(senderUserid, Status);
        }
    });
}
function SenderIdChangeStatus(senderUserid, Status) {
    var url = '/Admin/UserSenderIdRequest/ChangeStatus';
    let formData = {
        senderUserId: senderUserid,
        statusToUpdate: Status
    };

    $.post(url, formData, function (data, status) {
        showNotification('success', data.message);
        const grid = new MvcGrid(document.querySelector("#SenderIdGrid .mvc-grid"));
         grid.reload();
        //location.reload(true);
    });
    return false;
}

function OnSenderIdEditActionClicked(id) {
    $('#staticBackdropLabel').text('Edit SenderId');
    let formData = { SenderUserId: id };
    const url = '/SMS/ManageSenderId/GetSenderId';

    $.get(url, formData, function (data) {
        $('#dvAddEditSenderId').html(data);
        $('#mdlAddEditSenderId').modal('show');
    });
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
        if (senderIdValue.length < 4) {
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
            const grid = new MvcGrid(document.querySelector("#SenderIdGrid .mvc-grid"));
            grid.reload();
        } else {
            showNotification('danger', response.message);
        }
    }).fail(function (error) {
        alert('Error: ' + error.responseText);
    });
});
//AddEditSenderId