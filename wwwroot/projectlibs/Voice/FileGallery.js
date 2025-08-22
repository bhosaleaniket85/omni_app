
const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterUserName = document.getElementById('FilterUserName');
const FilterSoundFileName = document.getElementById('FilterSoundFileName');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("UserName", FilterUserName.value);
    grid.url.searchParams.set("SoundFileName", FilterSoundFileName.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));;
    FilterUserName.value = "";
    FilterSoundFileName.value = "";
    grid.url.searchParams.set("UserName", FilterUserName.value);
    grid.url.searchParams.set("SoundFileName", FilterSoundFileName.value);
    grid.reload();
});

function validateFile() {
    const inputFile = document.getElementById('uploadfile');
    const filePath = inputFile.value;
    // const allowedExtensions = /(\.csv)$/i;
    const allowedExtensions = /(\.wav|\.WAV)$/i;

    if (!allowedExtensions.exec(filePath)) {
        showNotification('danger', 'Only wav files are allowed.');
        inputFile.value = '';
        return false;
    } else {
        document.getElementById('fileError').innerHTML = '';
    }
    return true;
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
            var url = "/Voice/FileGallery/DeleteSoundFile";
            let formData = {
                SoundFileResourcesId: id,
            };
            $.get(url, formData, function (data, status) {//Sent get request to backend controller
                if (data.success) {
                    showNotification('success', data.message);
                    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                    grid.reload();
                } else {
                    showNotification('danger', data.message);
                }

            }).fail(function (error) {//catch the error and display response text
                showNotification('danger', 'Error : ' + error.responseText);// or whatever
            });
        }
    });
}