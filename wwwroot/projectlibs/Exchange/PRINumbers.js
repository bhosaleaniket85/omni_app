
function clearForm($form) {
    $form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}
$('#addPRINumber').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditPRINumber').modal('show');
});

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterNumber = document.getElementById('FilterNumber');
const FilterMaskNumber = document.getElementById('FilterMaskNumber');
const FilterUserName = document.getElementById('FilterUserName');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("Number", FilterNumber.value);
    grid.url.searchParams.set("MaskNumber", FilterMaskNumber.value);
    grid.url.searchParams.set("UserName", FilterUserName.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterNumber.value = "";
    FilterMaskNumber.value = "";
    FilterUserName.value = "";
    grid.url.searchParams.set("Number", FilterNumber.value);
    grid.url.searchParams.set("MaskNumber", FilterMaskNumber.value);
    grid.url.searchParams.set("UserName", FilterUserName.value);
    grid.reload();
});

function OnEditActoinClicked(id) {
    var PlaceHolderElement = $('#dvAddEdit');
    var url = "/Exchange/PRINumbers/GetPRINumber";
    PlaceHolderElement.empty();
    let formData = {
        PriNumberId: id,
    };
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        var data = document.getElementById('mdlAddEditPRINumber');
        $('#mdlAddEditPRINumber').modal('show')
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
            DeletePRINumber(id);
        }
    });
}

function DeletePRINumber(id) {

    $.ajax({
        type: "POST",
        url: '/Exchange/PRINumbers/DeletePRINumber',
        data: { PriNumberId: id },
        success: function (data) {
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            grid.reload();
        },
        error: function (xhr, status, error) {
            alert("Error: " + error);
        }
    });

}