$(document).ready(function () {
    $('#overwriteRecordsCheckbox').change(function () {
        var checkbox = $(this);
        var hiddenInput = $('#overwriteRecordsValue');
        hiddenInput.val(checkbox.prop('checked'));
        // Show SweetAlert when checkbox is checked
        if (checkbox.is(':checked')) {
            Swal.fire({
                title: 'Do you want to overwrite existing senderIds?',
                icon: 'question',
                showCancelButton: true,
                confirmButtonColor: 'var(--ar-primary)',
                cancelButtonColor: 'var(--ar-danger)',
                confirmButtonText: 'Yes',
                customClass: {
                    container: 'swal-container',
                    popup: 'swal-popup',
                    header: 'swal-header',
                    title: 'swal-title',
                    closeButton: 'swal-close-button',
                    icon: 'swal-icon',
                    image: 'swal-image',
                    content: 'swal-content',
                    input: 'swal-input',
                    actions: 'swal-actions',
                    confirmButton: 'swal-confirm-button',
                    cancelButton: 'swal-cancel-button',
                    footer: 'swal-footer'
                }
            }).then((result) => {
                if (result.isConfirmed) {
                    // Handle confirmation
                    // You can put your logic here if needed
                } else {
                    // Uncheck the checkbox if the user cancels
                    checkbox.prop('checked', false);
                }
            });
        }
    });
});
