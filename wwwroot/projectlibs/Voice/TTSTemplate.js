
function initializeSelect2() {
    $('#parameterNameSelect2').select2({
        dropdownParent: $('#mdlAddEditTemplate')
    });
    $('#userNameSelect2').select2({
        dropdownParent: $('#mdlAddEditTemplate')
    });
}

function clearForm($form) {
    $form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}
$('#addTemplate').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditTemplate').modal('show');
    initializeSelect2(); // Initialize Select2 after showing the modal
});

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterUserId = document.getElementById('FilterUserId');
const FilterTemplateName = document.getElementById('FilterTemplateName');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("UserId", FilterUserId.value);
    grid.url.searchParams.set("TemplateName", FilterTemplateName.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterUserId.value = "";
    FilterTemplateName.value = "";
    grid.url.searchParams.set("UserId", FilterUserId.value);
    grid.url.searchParams.set("TemplateName", FilterTemplateName.value);
    grid.reload();
});

function OnEditActoinClicked(id) {
    var PlaceHolderElement = $('#dvAddEdit');
    var url = "/Voice/TTSTemplate/GetTemplate";
    PlaceHolderElement.empty();
    let formData = {
        TemplateId: id,
    };
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        var data = document.getElementById('mdlAddEditTemplate');
        $('#mdlAddEditTemplate').modal('show');
        initializeSelect2(); // Initialize Select2 after showing the modal
    });
}
function OnDeleteActionClicked(id) {
    $.ajax({
        type: "POST",      
        url: '/Voice/TTSTemplate/DeleteTemplate',
        data: { templateId: id },
        success: function (data) {
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            alert(data); // Display the returned message
            grid.reload();
        },
        error: function (xhr, status, error) {
            alert("Error: " + error);
        }
    });
}


$("input[type=checkbox]").change(function () {
    if ($(this).prop("checked")) {
        $(this).val(true);
    } else {
        $(this).val(false);
    }
})

function OnViewClicked(id) {
    var EncryptId = id;
    var url = '/Voice/TTSTemplateConfiguration/Index';
    window.location.href = url + '?EncryptId=' + EncryptId;
    return false;
}