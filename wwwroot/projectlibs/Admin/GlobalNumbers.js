function validateFile() {
    const inputFile = document.getElementById('uploadfile');
    const filePath = inputFile.value;
    // const allowedExtensions = /(\.csv)$/i;
    const allowedExtensions = /(\.xls|\.xlsx)$/i;

    if (!allowedExtensions.exec(filePath)) {
        document.getElementById('fileError').innerHTML = 'Only xls and xlsx files are allowed.';
        inputFile.value = '';
        return false;
    } else {
        document.getElementById('fileError').innerHTML = '';
    }
    return true;
}

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterNumber = document.getElementById('FilterNumber');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("Number", FilterNumber.value);
    grid.reload();
})

btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterNumber.value = "";
    grid.url.searchParams.set("Number", FilterNumber.value);
    grid.reload();
});

$('#deleteSelected').on('click', function () {
    var selectedIds = $('.row-checkbox:checked').map(function () {
        return $(this).val();
    }).get();

    if (selectedIds.length == 0) {
        return;
    }

    Swal.fire({
        title: 'Are you sure?',
        text: "Do you want to delete Black Listed Numbers ?",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: 'var(--ar-primary)',
        cancelButtonColor: 'var(--ar-danger)',
        confirmButtonText: 'Yes, delete them!'
    }).then((result) => {
        if (result.isConfirmed) {
            var selectedIdsString = selectedIds.join(',');
            DeleteSelectedIds(selectedIdsString);
        }
    });
});

function DeleteSelectedIds(selectedIdsString) {
    var url = '/Admin/GlobalNumbers/DeleteSelected';

    $.ajax({
        url: url,
        type: "POST",
        data: { numbers: selectedIdsString },
        success: function (data, status) {
            showNotification('success', data.message);
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            grid.reload();
        },
        error: function (xhr, textStatus, errorThrown) {
            console.log('Error:', textStatus, errorThrown); // Logging error details
            showNotification('danger', xhr.responseText);
        }
    });
}


document.addEventListener("click", function () {
    var checkAll = document.getElementById("CheckAll");
    if (checkAll) {
        checkAll.addEventListener("change", function () {
            document.querySelectorAll("[id^='Check_']").forEach(checkbox => checkbox.checked = this.checked);
        });
    }
});

document.addEventListener('DOMContentLoaded', function () {
    const numberField = document.getElementById('numberField');
    const bulkUploadField = document.getElementById('bulkUploadField');
    const numberInput = document.querySelector('input[name="Number"]');
    const uploadFileInput = document.getElementById('uploadfile');

    // Initially show both fields
    numberField.style.display = 'block';
    bulkUploadField.style.display = 'block';

    numberInput.addEventListener('focus', function () {
        bulkUploadField.style.display = 'none';
    });
    numberInput.addEventListener('blur', function () {
        bulkUploadField.style.display = 'block';
    });

    // bulkUploadField.addEventListener('focus', function () {
    //     numberField.style.display = 'none';
    // });
    // bulkUploadField.addEventListener('blur', function () {
    //     numberField.style.display = 'block';
    // });
});
// Select all checkboxes
const checkboxes = document.querySelectorAll('.row-checkbox');

// Select the delete button
const deleteButton = document.getElementById('deleteSelected');

// Add event listener to checkboxes
checkboxes.forEach(checkbox => {
    checkbox.addEventListener('change', () => {
        // Check if at least one checkbox is checked
        const isAtLeastOneChecked = Array.prototype.some.call(checkboxes, checkbox => checkbox.checked);
        // Show or hide the delete button
        deleteButton.style.display = isAtLeastOneChecked ? 'block' : 'none';
    });
});
