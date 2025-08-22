
function clearForm($form) {
    $form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
    $('#divVoiceFiles').hide();
    $('#divSayDigit').hide();
}

$('#addTemplateConfig').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditTemplateConfig').modal('show');
    $("#ParameterVariable").attr("disabled", false);
    $("#AsteriskVariable").attr("disabled", false);
});

$('#addTemplateConfig').click(function () {
    PreCallChangefunc();
});

function PreCallChangefunc() {
    var PId = $("#ParameterVariable").find('option:selected').val();
    var Id = $("#AsteriskVariable").find('option:selected').val();

    if (PId.startsWith("F")) {
        $("#AsteriskVariable").val("File");
        $('#divVoiceFiles').show();
        $('#divSayDigit').hide();
    } else if (PId.startsWith("V")) {
        if (Id === "CustomTTS") {
            $("#AsteriskVariable").val("CustomTTS");
        } else if (Id === "SayNumber") {
            $("#AsteriskVariable").val("SayNumber");
        } else {
            $("#AsteriskVariable").val("SayDigit");
            if ($("#SayDigit").val() === "") {
                $("#SayDigit").val("True");
            }
        }
        $('#divVoiceFiles').hide();
        $('#divSayDigit').show();
    }
}

function validateAndSave() {
    var formValid = true;
    // Clear previous error messages
    document.querySelectorAll('.invalid-feedback').forEach(function (element) {
        element.style.display = 'none';
    });

    // Validate Parameter Name
    var parameterVariable = $("#ParameterVariable").val();
    if (parameterVariable === '') {
        $("#parameterVariableError").show();
        formValid = false;
    }

    // Validate Asterisk Variable
    var asteriskVariable = $("#AsteriskVariable").val();
    if (asteriskVariable === '') {
        $("#AsteriskVariableError").show();
        formValid = false;
    }

    // Validate Voice Files (only if visible)
    if ($("#divVoiceFiles").is(":visible")) {
        var voiceFiles = $("#VoiceFiles").val();
        if (voiceFiles === '') {
            $("#VoiceFilesError").show();
            formValid = false;
        }
    }

    // Validate SayDigit (only if visible)
    if ($("#divSayDigit").is(":visible")) {
        var sayDigit = $("#SayDigit").val();
        if (sayDigit === '') {
            $("#SayDigitError").show();
            formValid = false;
        }
    }

    // If form is valid, call SaveConfigData
    if (formValid) {
        SaveConfigData();
    }
}

function SaveConfigData() {
    var asteriskVariable = $("#AsteriskVariable").val();
    var parameterName = $("#ParameterVariable").val();
    var templateConfigId = $("#TemplateConfigId").val();
    var templateId = $("#TemplateId").val();
    var selectedVal;

    if (asteriskVariable === "SayDigit" || asteriskVariable === "CustomTTS" || asteriskVariable === "SayNumber") {
        selectedVal = $("#SayDigit").val();
    } else if (asteriskVariable === "File") {
        selectedVal = $("#VoiceFiles").val();
    }

    var formData = new URLSearchParams({
        AsteriskVariable: asteriskVariable,
        ParameterVariable: parameterName,
        ParameterData: selectedVal,
        TemplateConfigId: templateConfigId,
        TemplateId: templateId
    }).toString();

    $.ajax({
        type: "POST",    
        url: '/Voice/TTSTemplateConfiguration/AddUpdateTemplateConfig',
        data: formData,
        contentType: "application/x-www-form-urlencoded; charset=UTF-8",
        success: function (data) {
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
        },
        error: function (xhr, status, error) {
            alert("Error: " + error);
        },
        complete: function () {
            location.reload(true);
        }
    });

}

function OnEditActoinClicked(id) {
    var PlaceHolderElement = $('#dvAddEdit');
    var url = "/Voice/TTSTemplateConfiguration/GetConfigTemplate";
    PlaceHolderElement.empty();
    let formData = { templateConfigId: id };
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        PreCallChangefunc();    // called here for parameterData field value
        $('#mdlAddEditTemplateConfig').modal('show');
        // Disable fields to prevent changes during update
        $("#ParameterVariable").attr("disabled", true);
        $("#AsteriskVariable").attr("disabled", true);
    });
}

function OnDeleteActionClicked(id) {
    $.ajax({
        type: "POST",     
        url: '/Voice/TTSTemplateConfiguration/DeleteTemplate',
        data: { TemplateConfigId: id },
        success: function (data) {
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            alert('Template configuration deleted successfully');
            grid.reload();
        },
        error: function (xhr, status, error) {
            alert("Error: " + error);
        },
        complete: function () {
            location.reload(true);
        }
    });
}
