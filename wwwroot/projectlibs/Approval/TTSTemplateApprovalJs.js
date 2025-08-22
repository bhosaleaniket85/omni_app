$(document).on('click', '#btnTTSTemplateFilter', function () {
    const grid = new MvcGrid(document.querySelector("#TTSTemplateGrid .mvc-grid"));
    grid.url.searchParams.set("Status", $('#FilterTTSTemplateStatus').val());
    grid.url.searchParams.set("TemplateName", $('#FilterTTSTemplateName').val());
    grid.reload();
});

$(document).on('click', '#btnTTSTemplateClear', function () {
    $('#FilterTTSTemplateStatus').val('');
    $('#FilterTTSTemplateName').val('');

    const grid = new MvcGrid(document.querySelector("#TTSTemplateGrid .mvc-grid"));
    grid.url.searchParams.set("Status", '');
    grid.url.searchParams.set("TemplateName", '');
    grid.reload();
});


function OnTTSEditActoinClicked(ttsTemplateId) {
    try {
        let url = `/Voice/CreateTTSTemplate/AddEditTemplate${ttsTemplateId ? `?ttsTemplateId=${ttsTemplateId}` : ""}`;

        window.location.href = url;

    } catch (error) {
        console.error("Error:", error);
    }
}

function OnTTSTemplateDeleteActionClicked(ttsTemplateId) {
    Swal.fire({
        title: 'Are you sure?',
        text: "This action cannot be undone!",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#3085d6',
        confirmButtonText: 'Yes, delete it!',
        cancelButtonText: 'Cancel'
    }).then((result) => {
        if (result.isConfirmed) {
            $.ajax({
                type: "POST",
                url: '/Voice/CreateTTSTemplate/DeleteTtsTemplate',
                data: { ttsTemplateId: ttsTemplateId },
                success: function (data) {
                    const grid = new MvcGrid(document.querySelector("#TTSTemplateGrid  .mvc-grid"));

                    if (data.success) {
                        showNotification('success', data.message);
                        grid.reload();
                    } else {
                        showNotification('danger', data.message);
                    }
                },
                error: function (xhr, status, error) {
                    showNotification('danger', 'Something went wrong: ' + error);
                }
            });
        }
    });
}



function OnTTSTemplateChangeStatus(ttsTemplateId, Status) {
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
            TTSChangeStatus(ttsTemplateId, Status);
        }
    });
}

function TTSChangeStatus(ttsTemplateId, Status) {
    var url = '/Voice/CreateTTSTemplate/ChangeStatus';
    let formData = {
        ttsTemplateId: ttsTemplateId,
        statusToUpdate: Status
    };

    $.post(url, formData, function (data, status) {
        const grid = new MvcGrid(document.querySelector("#TTSTemplateGrid .mvc-grid"));

        if (data.success) {
            showNotification('success', data.message);
            grid.reload();
        } else {
            showNotification('error', data.message);
        }
    }).fail(function (xhr, textStatus, errorThrown) {
        showNotification('error', 'Something went wrong: ' + errorThrown);
    });

    return false;
}

