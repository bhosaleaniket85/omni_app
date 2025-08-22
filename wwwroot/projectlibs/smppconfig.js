function clearForm($form) {
    $form.find(':checkbox').prop('checked', false);
    $form.find(':input').val('');
}
$('#addServer').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditServer').modal('show');
});

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterServerIP = document.getElementById('FilterServerIP');
btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("ServerIP", FilterServerIP.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterServerIP.value = "";
    grid.url.searchParams.set("ServerIP", FilterServerIP.value);
    grid.reload();
});


// function OnDeleteActionClicked(id) {
//     var url = "@Url.Action("DeleteServer", "SmscConfigs", new { area = "SmppConfig" })";
//     let formData = {
//         SmppServerId: id,
//     };
//     $.get(url, formData, function (data, status) {//Sent get request to backend controller
//         alert("Deleted...");
//         const grid = new MvcGrid(document.querySelector(".mvc-grid"));
//         grid.reload();
//     }).fail(function (error) {//catch the error and display response text
//         alert('Error : ' + error.responseText) // or whatever
//     });
// }