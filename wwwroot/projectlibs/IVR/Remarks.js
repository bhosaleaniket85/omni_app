
function clearForm($form) {
    $form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}
$('#addRemark').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditRemark').modal('show');
});

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterUserId = document.getElementById('FilterUserId');
const FilterRemarkName = document.getElementById('FilterRemarkName');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("UserId", FilterUserId.value);
    grid.url.searchParams.set("RemarkName", FilterRemarkName.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterUserId.value = "";
    FilterRemarkName.value = "";
    grid.url.searchParams.set("UserId", FilterUserId.value);
    grid.url.searchParams.set("RemarkName", FilterRemarkName.value);
    grid.reload();
});

function OnEditActoinClicked(id) {
    var PlaceHolderElement = $('#dvAddEdit'); 
    var url = "/IVR/Remarks/GetRemark";
    PlaceHolderElement.empty();
    let formData = {
        RemarkId: id,
    };
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        var data = document.getElementById('mdlAddEditRemark');
        $('#mdlAddEditRemark').modal('show')
    });
}
function OnDeleteActionClicked(id) {
    Swal.fire({
        title: 'Are you sure?',
        text: "Do you want to delete ?",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Yes, delete it!'
    }).then((result) => {
        if (result.isConfirmed) {
            DeleteSenderId(id);
        }
    });
}
function DeleteSenderId(id) {
    $.ajax({
        type: "POST",
        url: '/IVR/Remarks/DeleteRemark',
        data: { RemarkId: id },
        success: function (data) {
            showNotification('success', data.message);
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            grid.reload();           
        },
        error: function (xhr, status, error) {
            showNotification('danger', error);
        }
    });
}
$("input[type=checkbox]").change(function () {
    if ($(this).prop("checked")) {
        $(this).val(true);
    } else {
        $(this).val(false);
    }
})