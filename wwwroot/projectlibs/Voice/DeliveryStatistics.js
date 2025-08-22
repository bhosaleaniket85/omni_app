$(document).ready(function () {
    const $select = $('#Username').select2({
        placeholder: 'Select Username',
        allowClear: true,
        templateSelection: (data) => {
            if (data.id === 'all') {
                return 'Select All';
            }
            return data.text;
        },
        templateResult: (data) => {
            if (data.id === 'all') {
                return $('<span>Select All</span>');
            }
            return $('<span>' + data.text + '</span>');
        }
    });

    $select.on('change', function () {
        debugger;
        const selectedValue = $(this).val();
        if (selectedValue.includes('all')) {
            const allValues = Array.from($('#Username option'))
                .filter((option) => option.value && option.value !== 'all' && option.value !== '')
                .map((option) => option.value);
            $('#Username option[value="all"]').val(allValues.join(','));
            $('#SelectedUsernames').val(allValues.join(','));
            $select.val(allValues.join(',')).trigger('change.select2');
        } else {
            $('#SelectedUsernames').val(selectedValue.join(','));
        }
    });
});
document.getElementById("btnStatistics").addEventListener("click", function () {
    const fromDateInput = document.getElementById("FromDate").value;
    const toDateInput = document.getElementById("ToDate").value;
    const selectedOptions = document.getElementById("Username").selectedOptions;
    const currentUserId = document.getElementById("CurrentUserId").value;

    // Hide previous errors
    document.getElementById("FromDateError").style.display = "none";
    document.getElementById("ToDateError").style.display = "none";
    document.getElementById("UsernameError").style.display = "none";

    let hasError = false;

    if (!fromDateInput) {
        document.getElementById("FromDateError").style.display = "block";
        hasError = true;
    }
    if (!toDateInput) {
        document.getElementById("ToDateError").style.display = "block";
        hasError = true;
    }

    let usernames = Array.from(selectedOptions).map(option => option.value);
    if (usernames.length === 0 || usernames[0] === "") {
        document.getElementById("UsernameError").style.display = "block";
        hasError = true;
    }

    if (hasError) return;

    // Format dates
    const fromDate = `${fromDateInput} 00:00:00.000`;
    const toDate = `${toDateInput} 23:59:59.999`;

    if (usernames.length === 0 || usernames[0] === "") {
        usernames = [currentUserId];
    }

    const usernamesQuery = usernames.join(',');

    // Reveal hidden grid container
    const contentDiv = document.getElementById("dynamicContent");
    contentDiv.classList.remove("d-none");

    // Get MvcGrid instance (ensure it's already rendered in DOM)
    const gridElement = document.querySelector(".mvc-grid");
    if (!gridElement) return;

    const grid = new MvcGrid(gridElement);

    // Set search parameters
    grid.url.searchParams.set("fromDate", fromDate);
    grid.url.searchParams.set("toDate", toDate);
    grid.url.searchParams.set("username", usernamesQuery);
    grid.url.searchParams.delete("grid-page"); // Reset to first page

    // Reload grid (without loader)
    grid.reload().catch(error => {
        console.error("Error loading grid:", error);
    });
});

function loadFilterAndGrid() {
    return `
    <div id="dataFilterContainer" class="accordion" id="DataFilter">
        <div class="accordion-item">
            <h2 class="accordion-header" id="headingOne">

            </h2>
            <div id="collapseOne" class="accordion-collapse collapse" aria-labelledby="headingOne" data-bs-parent="#DataFilter">
                <div class="accordion-body">

                </div>
            </div>
        </div>
    </div>
    `;
}
document.getElementById("btnExport").addEventListener("click", function () {
    var fromDate = document.getElementById("FromDate").value;
    var toDate = document.getElementById("ToDate").value;
    var selectedOptions = document.getElementById("Username").selectedOptions;
    var usernames = Array.from(selectedOptions).map(option => option.value);
    var currentUserId = document.getElementById("CurrentUserId").value;
    document.getElementById("FromDateError").style.display = "none";
    document.getElementById("ToDateError").style.display = "none";
    document.getElementById("UsernameError").style.display = "none";
    var hasError = false;
    if (!fromDate) {
        document.getElementById("FromDateError").style.display = "block";
        hasError = true;
    }
    if (!toDate) {
        document.getElementById("ToDateError").style.display = "block";
        hasError = true;
    }
    if (usernames.length === 0 || usernames[0] === "") {
        document.getElementById("UsernameError").style.display = "block";
        hasError = true;
    }
    if (hasError) {
        return;
    }
    fromDate += ' 00:00:00.000';
    toDate += ' 23:59:59.999';
    if (usernames.length === 0 || usernames[0] === "") {
        usernames = [currentUserId];
    }
    var usernamesString = usernames.join(',');
    var url = '/Voice/DeliveryStatistics/ExportDeliveryStatistics';

    url += `?fromDate=${encodeURIComponent(fromDate)}&toDate=${encodeURIComponent(toDate)}&usernames=${encodeURIComponent(usernamesString)}`;
    window.location.href = url;
});
function clearErrors() {
    document.getElementById('fromDateError').innerText = '';
    document.getElementById('toDateError').innerText = '';
}
function Statistics() {
    document.getElementById("loader").style.display = "block";
    clearErrors();
    var form = document.getElementById('statisticsForm1');
    var formData = new FormData(form);
    var fromDate = formData.get('FromDate');
    var toDate = formData.get('ToDate');
    let hasError = false;
    if (!fromDate) {
        document.getElementById('fromDateError').innerText = 'Please select From Date.';
        hasError = true;
    }
    if (!toDate) {
        document.getElementById('toDateError').innerText = 'Please select To Date.';
        hasError = true;
    }
    if (hasError) {
        document.getElementById("loader").style.display = "none";
        return;
    }
    var queryString = `fromDate=${encodeURIComponent(fromDate)}&toDate=${encodeURIComponent(toDate)}`;
    fetch('/Voice/DeliveryStatistics/UserDeliveryStatisticsList?' + queryString, {
        method: 'GET',
        headers: {
            'Content-Type': 'application/json',
            'Accept': 'application/json'
        }
    })
        .then(response => response.text())
        .then(html => {
            document.getElementById("loader").style.display = "none";
            var container = document.getElementById('dynamicContent');
            container.innerHTML = loadFilterAndGrid() + html;
        })
        .catch(error => {
            document.getElementById("loader").style.display = "none";
            console.error('Error:', error);
        });
}
function Export() {
    clearErrors();
    var form = document.getElementById('statisticsForm1');
    var formData = new FormData(form);
    var fromDate = formData.get('FromDate');
    var toDate = formData.get('ToDate');
    if (!fromDate || !toDate) {
        if (!fromDate) {
            document.getElementById('fromDateError').innerText = 'Please select From Date.';
        }
        if (!toDate) {
            document.getElementById('toDateError').innerText = 'Please select To Date.';
        }
        return;
    }
    var downloadForm = document.createElement('form');
    downloadForm.method = 'GET';
    downloadForm.action = '/Voice/DeliveryStatistics/UserExportDeliveryStatistics';
    var fromDateInput = document.createElement('input');
    fromDateInput.type = 'hidden';
    fromDateInput.name = 'fromDate';
    fromDateInput.value = fromDate;
    downloadForm.appendChild(fromDateInput);
    var toDateInput = document.createElement('input');
    toDateInput.type = 'hidden';
    toDateInput.name = 'toDate';
    toDateInput.value = toDate;
    downloadForm.appendChild(toDateInput);
    document.body.appendChild(downloadForm);
    downloadForm.submit();
    document.body.removeChild(downloadForm);
}
