// Please see documentation at https://docs.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

//Add by Nisha (I used it many places. So, Do not delete it.)
//Add class 'mobileNumber' for the use
//For the mobile number validation 
$('.mobileNumber').on('input', function () {
    var mobileNumberInputs = document.getElementsByClassName('mobileNumber');
    debugger;
    for (var i = 0; i < mobileNumberInputs.length; i++) {  // Loop through each input element
        mobileNumberInputs[i].addEventListener('input', function (event) { // Add input event listener to each input element
            var inputValue = event.target.value; // Get the input value
            var numericValue = inputValue.replace(/\D/g, ''); // Remove any non-numeric characters from the input
            if (inputValue !== numericValue) {
                $('#CellNumberError').text('Please enter only numeric.').show();
            }
            else {
                $('#CellNumberError').text('').hide();
            }
            var trimmedValue = numericValue.slice(0, 12);  // Limit the input to 10 characters +2 for prefix
            event.target.value = trimmedValue; // Update the input value
        });
    }
});

//For the notification
//Used for manage user (partialviews)
function showNotification(type, message) {
    var notificationContainer = $('#notificationContainer');
    // Determine the icon based on the notification type
    var iconHTML = '';
    var MsgHeader = '';
    var TextColor = '';
    if (type === 'danger') {
        iconHTML = '<i class="ai-circle-slash fs-lg me-2"></i>';
        MsgHeader = 'Error';
        TextColor = 'danger';
    } else if (type === 'success') {
        iconHTML = '<lord-icon src="https://cdn.lordicon.com/guqkthkk.json" colors="primary:#ffffff" trigger="loop" style="width:20px;height:20px"></lord-icon>';
        MsgHeader = 'Success';
        TextColor = 'success';
    }
    else {
        iconHTML = '<lord-icon src="https://cdn.lordicon.com/akqsdstj.json" trigger="loop" colors="primary:#ffffff,secondary:#eeaa66" style="width:20px;height:20px"></lord-icon>';
        MsgHeader = 'Warning';
        TextColor = 'warning';
    }
    var toastHTML = `<div class="toast align-items-center text-white bg-${type} border-0" role="alert" aria-live="assertive" aria-atomic="true" data-bs-autohide="false">
                            <div class="d-flex toast-header text-white">
                                    ${iconHTML}
                                        <span class="me-auto"> ${MsgHeader} </span>
                            <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
                        </div>
                                <div class="toast-body bg-white text-${TextColor}">
                                ${message}
                            </div>
                    </div>`;
    notificationContainer.append(toastHTML);
    // Initialize and show the toast
    var toast = new bootstrap.Toast(notificationContainer.children('.toast').last()[0]);
    toast.show();
    // Optionally remove the toast after a timeout (if not using autohide)
    setTimeout(function () {
    notificationContainer.children('.toast').first().remove();
    }, 3500);
}