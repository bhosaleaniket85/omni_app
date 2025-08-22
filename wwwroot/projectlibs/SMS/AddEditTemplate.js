
$(document).ready(function () {
    $(".select2").select2({ placeholder: 'Select SenderId' });
    $('#myForm').submit(function (event) {
        var templateModeSelected = $('input[name="TemplateMode"]:checked').length > 0;
        if (!templateModeSelected) {
            $('#templateModeError').text('Please select a Template Mode.').show();
            event.preventDefault();
        }
    });

    $('#DLTTemplateId').on('input', function () {
        var dltTemplateIdValue = $(this).val();
        if (isNaN(dltTemplateIdValue)) {
            $('#dltTemplateIdError').text('Please enter only numeric characters.').show();
        } else {
            $('#dltTemplateIdError').hide();
        }
    });
    $('.template-mode-radio').change(function () {
        if ($('input[name="TemplateMode"]:checked').length > 0) {
            $('#templateModeError').hide();
        }
    });
});

function insertAtCursor(text) {
    const textarea = document.querySelector('textarea');
    if (document.selection) {  // For Internet Explorer
        textarea.focus();
        const sel = document.selection.createRange();
        sel.text = text;
    } else if (textarea.selectionStart || textarea.selectionStart === 0) {  // For modern browsers
        const startPos = textarea.selectionStart;
        const endPos = textarea.selectionEnd;

        textarea.value = textarea.value.substring(0, startPos) + text + textarea.value.substring(endPos, textarea.value.length);
        textarea.setSelectionRange(startPos + text.length, startPos + text.length);
    } else {  // For other browsers
        textarea.value += text;
    }
}

