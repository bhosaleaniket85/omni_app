$(document).on('click', '#btnFileFilter', function () {
    const grid = new MvcGrid(document.querySelector("#FileApprovalGrid .mvc-grid"));

    grid.url.searchParams.set("UserName", $('#FilterFileUserName').val());
    grid.url.searchParams.set("SoundFileName", $('#FilterSoundFileName').val());

    grid.reload();
});

$(document).on('click', '#btnFileClear', function () {
    $('#FilterFileUserName').val('');
    $('#FilterSoundFileName').val('');

    const grid = new MvcGrid(document.querySelector("#FileApprovalGrid .mvc-grid"));

    grid.url.searchParams.set("UserName", '');
    grid.url.searchParams.set("SoundFileName", '');

    grid.reload();
});


function ApproveDisapproveFile(FileId, UserId, Status) {
    var url = '/Voice/ManageSoundResources/FileApproveDisApprove';
    var UserId = UserId;
    var SourceId = FileId;
    var StatusToUpdate = Status;
    var dataToBeSent = "SourceId=" + SourceId + '&' + "UserId=" + UserId + '&' + "StatusToUpdate=" + StatusToUpdate;

    $.post(url, dataToBeSent, function (data) {
        if (data.success) {
            const grid = new MvcGrid(document.querySelector("#FileApprovalGrid .mvc-grid"));
            grid.reload();
            showNotification('success', data.message);
        } else {
            showNotification('danger', data.message);
        }

    });

    return false;
}

// Handle check-all for File Approval grid
$(document).on('change', '.file-check-all', function () {
    $('.file-row-checkbox').prop('checked', this.checked);
});

// Delete selected for File Approval grid only
$(document).on('click', '#file-delete-selected', function () {
    var selectedIds = $('.file-row-checkbox:checked').map(function () {
        return $(this).val();
    }).get();

    if (selectedIds.length === 0) {
        Swal.fire({
            icon: 'warning',
            title: 'No Selection',
            text: 'Please select at least one item to delete.'
        });
        return;
    }

    Swal.fire({
        title: 'Are you sure?',
        text: 'Do you really want to delete the selected items?',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#3085d6',
        confirmButtonText: 'Yes, delete',
        cancelButtonText: 'Cancel'
    }).then((result) => {
        if (result.isConfirmed) {
            $.ajax({
                type: "POST",
                url: '/Voice/ManageSoundResources/DeleteSelected',
                data: { ids: selectedIds },
                success: function (data) {
                    showNotification('success', data.message);
                    const grid = new MvcGrid(document.querySelector("#FileApprovalGrid .mvc-grid"));
                    grid.reload();
                },
                error: function (xhr, status, error) {
                    showNotification('danger', 'Error: ' + error);
                }
            });
        }
    });
});



