
function clearForm($form) {
    $form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}
$('#addDepartment').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditDepartment').modal('show');
});

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterUserId = document.getElementById('FilterUserId');
const FilterDepartmentName = document.getElementById('FilterDepartmentName');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("UserId", FilterUserId.value);
    grid.url.searchParams.set("DepartmentName", FilterDepartmentName.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterUserId.value = "";
    FilterDepartmentName.value = "";
    grid.url.searchParams.set("UserId", FilterUserId.value);
    grid.url.searchParams.set("DepartmentName", FilterDepartmentName.value);
    grid.reload();
});

function OnEditActoinClicked(id) {
    var PlaceHolderElement = $('#dvAddEdit');
    var url = '/IVR/Department/GetDepartment';
    PlaceHolderElement.empty();
    let formData = {
        DepartmentId: id,
    };
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        var data = document.getElementById('mdlAddEditGetDepartment');
        $('#mdlAddEditDepartment').modal('show')
    });
}

function OnDeleteActionClicked(id) {
    Swal.fire({
        title: 'Are you sure?',
        text: 'Do you really want to delete this item?',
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
                url: '/IVR/Department/DeleteDepartment',
                data: { DepartmentId: id },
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
    });
}
$("input[type=checkbox]").change(function () {
    if ($(this).prop("checked")) {
        $(this).val(true);
    } else {
        $(this).val(false);
    }
})