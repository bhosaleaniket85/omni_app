//Filter the Data
const ErrorCode = document.getElementById('ErrorCode');
const CodeStatus = document.getElementById('CodeStatus');
const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterErrorCode = document.getElementById('FilterErrorCode');
const FilterCodeStatus = document.getElementById('FilterCodeStatus');
btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("ErrorCode", FilterErrorCode.value);
    grid.url.searchParams.set("CodeStatus", FilterCodeStatus.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterErrorCode.value = "";
    FilterCodeStatus.value = "";
    grid.url.searchParams.set("ErrorCode", FilterErrorCode.value);
    grid.url.searchParams.set("CodeStatus", FilterCodeStatus.value);
    grid.reload();
});
//For get the checked checkbox value
$("input[type=checkbox]").change(function () {
    if ($(this).prop("checked")) {
        $(this).val(true);
    } else {
        $(this).val(false);
    }
})
//Clear the form data
function clearForm($form) {
    $form.find(':input:not(:submit)').val('');
    //$form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}
//On Add click modal open
$('#addErrorCode').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditErrorCode').modal('show');
    $('#modal-title').text('Create Error Code');
});

//For edit smpp error code
function EditData(smppErrorCodeId) {
    debugger;
    var PlaceHolderElement = $('#dvAddEditErrorCode');
    $('#modal-title').text('Edit Error Code');
    let formData = {
        smppErrorCodeId: smppErrorCodeId
    };
    const url = '/SmppConfig/GatewayErrorCodes/GetErrorCodes';
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        $('#mdlAddEditErrorCode').modal('show');
    });
}

//For delete smpp error code
function DeleteData(smppErrorCodeId) {
    Swal.fire({
        title: 'Are you sure?',
        text: "You won't be able to revert this!",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Yes, delete it!'
    }).then((result) => {
        if (result.isConfirmed) {
            //const Url = '@Url.Action("DeleteErrorCodes", "GatewayErrorCodes", new { area = "SmppConfig" })';
            const Url = '/SmppConfig/GatewayErrorCodes/DeleteErrorCodes';
            let formData = {
                smppErrorCodeId: smppErrorCodeId
            };
            $.post(Url, formData, function (data) {
                showNotification('success', data.message);
                const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                grid.reload();
            }).fail(function (error, data) {
                //alert("Error: " + error);
                showNotification('danger', error);
            });
        }
    });
}