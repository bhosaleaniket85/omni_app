
function alphaOnly(event) {
    var key = event.keyCode;
    return ((key >= 65 && key <= 90) || key == 8);
};

function numericOnly(event) {
    var key = event.keyCode;
    return ((key >= 48 && key <= 57) || key == 8);
};

function clearForm($form) {
    $form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}
$('#addMSCCodes').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditMSCCode').modal('show');
});

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterUserId = document.getElementById('FilterSeries');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("Series", FilterSeries.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterSeries.value = "";
    grid.url.searchParams.set("Series", FilterSeries.value);
    grid.reload();
});

function OnEditActoinClicked(id) {
    var PlaceHolderElement = $('#dvAddEdit');
    var url = '/IVR/MSCCodes/GetMSCCode';
    PlaceHolderElement.empty();
    let formData = {
        MSCCodesId: id,
    };
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        var data = document.getElementById('mdlAddEditMSCCode');
        $('#mdlAddEditMSCCode').modal('show')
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
        url: '/IVR/MSCCodes/DeleteMSCCode',
        data: { MSCCodesId: id },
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