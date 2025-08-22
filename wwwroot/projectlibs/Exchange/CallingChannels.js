function clearForm($form) {
    $form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}
$('#addCallingChannel').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditCallingChannel').modal('show');
});

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterCallingChannel = document.getElementById('FilterCallingChannel');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("CallingChannel", FilterCallingChannel.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterCallingChannel.value = "";
    grid.url.searchParams.set("CallingChannel", FilterCallingChannel.value);
    grid.reload();
});

function OnEditActoinClicked(id) {
    var PlaceHolderElement = $('#dvAddEdit'); 
    var url = "/Exchange/CallingChannels/GetCallingChannel";
    PlaceHolderElement.empty();
    let formData = {
        CallingChannelId: id,
    };
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        var data = document.getElementById('mdlAddEditCallingChannel');
        $('#mdlAddEditCallingChannel').modal('show')
    });
}

function OnDeleteActionClicked(id) {
    Swal.fire({
        title: 'Are you sure?',
        text: "Do you want to delete Calling Channel ?",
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
    var url = "/Exchange/CallingChannels/DeleteCallingChannel";
    let formData = {
        CallingChannelId: id,
    };
    $.get(url, formData, function (data, status) {//Sent get request to backend controller
        const grid = new MvcGrid(document.querySelector(".mvc-grid"));

        grid.reload();
    }).fail(function (error) {//catch the error and display response text
        alert('Error : ' + error.responseText)
    });
}

$("input[type=checkbox]").change(function () {
    if ($(this).prop("checked")) {
        $(this).val(true);
    } else {
        $(this).val(false);
    }
})