$(document).ready(function () {
    // Check all checkbox logic
    $(document).on('change', '#CheckAll', function () {
        $('.row-checkbox').prop('checked', this.checked);
    });

    // Delete button click handler
    $(document).on('click', '#deleteRCSTemplateSelected', function () {
        const selectedIds = $('.row-checkbox:checked').map(function () {
            return $(this).val();
        }).get();

        if (selectedIds.length === 0) {
            return Swal.fire("Warning", "Please select checkbox to delete.", "warning");
        }

        Swal.fire({
            title: 'Are you sure?',
            text: "Do you want to delete RCS Templates?",
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: 'var(--ar-primary)',
            cancelButtonColor: 'var(--ar-danger)',
            confirmButtonText: 'Yes, delete them!'
        }).then((result) => {
            if (result.isConfirmed) {
                DeleteRCSTemplateSelectedIds(selectedIds.join(','));
            }
        });
    });

    function DeleteRCSTemplateSelectedIds(selectedIdsString) {
        $.ajax({
            url: '/RCSMessage/RCSTemplate/DeleteSelected',
            type: 'POST',
            data: { rcsTemplateId: selectedIdsString },
            traditional: true,
            success: function (data) {
                showNotification('success', data.message);
                const grid = new MvcGrid(document.querySelector("#RCSTemplateGrid .mvc-grid"));
                grid.reload();
            },
            error: function (xhr) {
                let message = "An unexpected error occurred.";
                try {
                    const response = JSON.parse(xhr.responseText);
                    message = response.message || message;
                } catch (e) {
                    message = xhr.responseText || message;
                }

                showNotification('danger', message);
            }
        });
    }
});

function OnViewActionClicked(rcsTemplateId) {
    // First, load the partial view into the div
    fetch('/RCSMessage/RCSTemplate/MobilePreview?rcsTemplateId=' + rcsTemplateId)
        .then(response => response.text())
        .then(html => {
            document.getElementById('dvControlFlow').innerHTML = html;

            // Now, open the Bootstrap offcanvas
            var offcanvasElement = document.getElementById('offCanEventAction');
            var offcanvas = bootstrap.Offcanvas.getOrCreateInstance(offcanvasElement);
            offcanvas.show();
        })
        .catch(error => {
            console.error('Error loading preview:', error);
        });
}
// Clear form fields function
function ClearData() {
    $('#FilterRCSTemplateName').val('');
    $('#FilterRCSTemplateStatus').val('');
    $('#FilterRCSTemplateType').val('');
    $('#FilterRCSUserName').val('');
}

// Filter button logic
$(document).on('click', '#btnRCSTemplateFilter', function () {
    const grid = new MvcGrid(document.querySelector("#RCSTemplateGrid .mvc-grid"));

    grid.url.searchParams.set("TemplateName", $('#FilterRCSTemplateName').val());
    grid.url.searchParams.set("TemplateStatus", $('#FilterRCSTemplateStatus').val());
    grid.url.searchParams.set("TemplateType", $('#FilterRCSTemplateType').val());
    grid.url.searchParams.set("UserName", $('#FilterRCSUserName').val());

    grid.reload();
});

// Clear button logic
$(document).on('click', '#btnRCSTemplateClear', function () {
    $('#FilterRCSTemplateName').val('');
    $('#FilterRCSTemplateStatus').val('');
    $('#FilterRCSTemplateType').val('');
    $('#FilterRCSUserName').val('');

    const grid = new MvcGrid(document.querySelector("#RCSTemplateGrid .mvc-grid"));

    grid.url.searchParams.set("TemplateName", '');
    grid.url.searchParams.set("TemplateStatus", '');
    grid.url.searchParams.set("TemplateType", '');
    grid.url.searchParams.set("UserName", '');

    grid.reload();
});


function OnViewActionClicked(rcsTemplateId) {
    // First, load the partial view into the div
    fetch('/RCSMessage/RCSTemplate/MobilePreview?rcsTemplateId=' + rcsTemplateId)
        .then(response => response.text())
        .then(html => {
            document.getElementById('dvControlFlow').innerHTML = html;

            // Now, open the Bootstrap offcanvas
            var offcanvasElement = document.getElementById('offCanEventAction');
            var offcanvas = bootstrap.Offcanvas.getOrCreateInstance(offcanvasElement);
            offcanvas.show();
        })
        .catch(error => {
            console.error('Error loading preview:', error);
        });
}
//for approve RCSTemplateId
function Approve(RCSTemplateId) {
    var url = '/RCSMessage/RCSTemplate/ApproveTemplate';
    $.post(url, { rcsTemplateId: RCSTemplateId }, function (response) {
        if (response.success) {
            const grid = new MvcGrid(document.querySelector("#RCSTemplateGrid  .mvc-grid"));
            grid.reload();
            showNotification('success', response.message);
        } else {
            showNotification('danger', response.message);
        }
    }).fail(function (error) {
        alert("Error: " + error.responseText);
    });
}

// function reloadTemplateGrid() {
//     const gridUrl = '@Url.Action("RCSTemplateList", "RCSTemplate", new { area = "RCSMessage" })';

//     $.get(gridUrl, function (html) {
//         $('#divTemplateListContent').html(html);

//         // Re-initialize MvcGrid (if needed)
//         const grid = new MvcGrid(document.querySelector(".mvc-grid"));
//         grid.reload(); // optional, in case immediate reload is required
//     });
// }
//For reject template
let currentRCSTemplateId = null;

function Reject(RCSTemplateId) {
    // save the id globally
    currentRCSTemplateId = RCSTemplateId;

    // clear previous remarks
    $("#rejectRemarks").val("");

    // open modal
    $("#rejectModal").modal("show");
}

// on submit click
$(document).on("click", "#submitReject", function () {
    var remarks = $("#rejectRemarks").val();

    var url = '/RCSMessage/RCSTemplate/RejectTemplate';
    var data = {
        rcsTemplateId: currentRCSTemplateId,
        remarks: remarks
    };

    $.ajax({
        url: url,
        type: "POST",
        data: data, // send as form-urlencoded (default)
        success: function (response) {
            if (response.success) {
                $("#rejectModal").modal("hide");

                const grid = new MvcGrid(document.querySelector("#RCSTemplateGrid .mvc-grid"));
                grid.reload();

                showNotification('success', response.message);
            } else {
                showNotification('danger', response.message);
            }
        },
        error: function (error) {
            alert("Error: " + error.responseText);
        }
    });
});


//function Reject(RCSTemplateId) {
//    var url = '/RCSMessage/RCSTemplate/RejectTemplate';
//    $.post(url, { rcsTemplateId: RCSTemplateId }, function (response) {
//        if (response.success) {
//            const grid = new MvcGrid(document.querySelector("#RCSTemplateGrid .mvc-grid"));
//            grid.reload();
//            showNotification('success', response.message);
//        } else {
//            showNotification('danger', response.message);
//        }
//    }).fail(function (error) {
//        alert("Error: " + error.responseText);
//    });
//}


function redirectToTemplate() {
    window.location.href = "/RCSMessage/RCSTemplate/AddEditTemplate";
}

function OnEditActionClicked(rcsTemplateId) {
    try {
        let url = `/RCSMessage/RCSTemplate/AddEditTemplate${rcsTemplateId ? `?rcsTemplateId=${rcsTemplateId}` : ""}`;

        // Redirect to the URL
        window.location.href = url;

    } catch (error) {
        console.error("Error:", error);
    }
}
