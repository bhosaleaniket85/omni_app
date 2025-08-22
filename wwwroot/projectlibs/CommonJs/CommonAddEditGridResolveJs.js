/// <summary>
/// Author : Aamin
/// Binds a form submission event handler for standard (non-file) forms,
/// intercepts the submit event, sends a serialized POST request,
/// displays notifications, and refreshes the MvcGrid upon success not the full page.
/// </summary>
/// <param name="formId">The selector for the form to bind (e.g., "#myForm").</param>
/// <param name="modalId">The selector for the modal to close on success (e.g., "#myModal").</param>

function bindFormSubmissionGridResolve(formId, modalId) {
    // Prevent duplicate binding
    $(document).off('submit', formId); // unbind first

    $(document).on('submit', formId, function (event) {
        console.log('Form submit intercepted:', formId);
        event.preventDefault();

        var form = $(this);
        var url = form.attr('action');
        var formData = form.serialize();

        $.post(url, formData, function (response) {
            if (response.success) {
                $(modalId).modal('hide');
                form.trigger('reset');
                showNotification('success', response.message);
                const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                grid.reload();
            } else {
                showNotification('danger', response.message);
            }
        }).fail(function (error) {
            showNotification('danger','Error: ' + error.responseText);
        });
    });
}


/// <summary>
/// Author : Aamin
/// Binds a form submission event handler specifically for file upload forms,
/// submits the form using FormData to support multipart/form-data,
/// displays notifications, resets the form and modal on success,
/// and reloads the MvcGrid not full page.
/// </summary>
/// <param name="formId">The selector for the form to bind (e.g., "#uploadForm").</param>
/// <param name="modalId">The selector for the modal to close on success (e.g., "#uploadModal").</param>

function bindBulkFileUploadForm(formId, modalId) {
    // Prevent duplicate bindings
    $(document).off('submit', formId);

    $(document).on('submit', formId, function (event) {
        event.preventDefault();
        console.log('Bulk file upload form submitted:', formId);

        const form = $(this)[0]; 
        const formData = new FormData(form); // Automatically includes files + other inputs

        const actionUrl = $(this).attr('action');

        $.ajax({
            url: actionUrl,
            type: 'POST',
            data: formData,
            contentType: false, // Important for multipart/form-data
            processData: false, // Don't process as query string
            success: function (response) {
                if (response.success) {
                    if (modalId) {
                        $(modalId).modal('hide');
                    }

                    $(form).trigger('reset');
                    showNotification('success', response.message);

                    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                    grid.reload();
                } else {
                    showNotification('danger', response.message);
                }
            },
            error: function (xhr) {
                showNotification('danger', 'Error: ' + xhr.responseText);
            }
        });
    });
}
