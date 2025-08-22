//Filter Data
const GroupName = document.getElementById('GroupName');
const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterGroupName = document.getElementById('FilterGroupName');
btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("GroupName", FilterGroupName.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterGroupName.value = "";
    grid.url.searchParams.set("GroupName", FilterGroupName.value);
    grid.reload();
});

function exportData(groupId, fileType) {
    // Define the URL based on the selected file type
    var url = `/Client/ExportContacts/Export${fileType}?groupId=${groupId}`;
    window.location.href = url;
    // Create a hidden iframe to trigger the file download
    // var iframe = document.createElement('iframe');
    // iframe.style.display = 'none';
    // iframe.src = url;
    // document.body.appendChild(iframe);
    // // Remove the iframe after a short delay (allowing time for the download)
    // setTimeout(function () {
    //     document.body.removeChild(iframe);
    // }, 1000);

}

function ExportTextData(groupId) {
    exportData(groupId, 'Text');
    //window.location.href = '/Client/ExportContacts/ExportText/' + groupId;
}

function ExportExcelData(groupId) {
    exportData(groupId, 'Excel');
}

function ExportCsvData(groupId) {
    exportData(groupId, 'Csv');
}