//Filter Data
const CellNumber = document.getElementById('CellNumber');
const EmailId = document.getElementById('EmailId');
const Name = document.getElementById('Name');
const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterCellNumber = document.getElementById('FilterCellNumber');
const FilterEmailId = document.getElementById('FilterEmailId');
const FilterName = document.getElementById('FilterName');
btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("CellNumber", FilterCellNumber.value);
    grid.url.searchParams.set("EmailId", FilterEmailId.value);
    grid.url.searchParams.set("Name", FilterName.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterCellNumber.value = "";
    FilterEmailId.value = "";
    FilterName.value = "";
    grid.url.searchParams.set("CellNumber", FilterCellNumber.value);
    grid.url.searchParams.set("EmailId", FilterEmailId.value);
    grid.url.searchParams.set("Name", FilterName.value);
    grid.reload();
});

function EditData(ContactId) {
    $('#myModel').modal('show');
    $('#modal-title').text('Edit Contact');
    var PlaceHolderElement = $('#dvEditContact');
    $('#ContactId').val(ContactId);
    let formData = {
        ContactId: ContactId
    };
    var url = '/Client/ManageContacts/GetContacts';
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        $('#myModel').modal('show')
    });
}
function DeleteData(ContactId) {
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
            var url = '/Client/ManageContacts/DeleteContacts';
            $.post(url, { contactId: ContactId }, function (data) {
                const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                location.reload(true);
            }).fail(function (error) {
                Swal.fire({
                    icon: 'error',
                    title: 'Error',
                    text: 'Error: ' + error.responseText
                });
            });
        }
    });
}