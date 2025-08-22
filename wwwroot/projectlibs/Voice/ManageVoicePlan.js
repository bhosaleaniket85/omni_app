
function clearForm($form) {
    $form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}

$('#addPlan').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditVoicePlan').modal('show');
});

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterPlanName = document.getElementById('FilterPlanName');
const FilterPlanType = document.getElementById('FilterPlanType');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("PlanName", FilterPlanName.value);
    grid.url.searchParams.set("PlanType", FilterPlanType.value);
    grid.reload();
})

btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterPlanName.value = "";
    FilterPlanType.value = "";
    grid.url.searchParams.set("PlanName", FilterPlanName.value);
    grid.url.searchParams.set("PlanType", FilterPlanType.value);
    grid.reload();
});

function OnEditActoinClicked(id) {
    var PlaceHolderElement = $('#dvAddEdit');
    var url = "/Voice/ManageVoicePlan/GetVoicePlan";
    PlaceHolderElement.empty();
    let formData = {
        VoicePlanId: id,
    };
    $.get(url, formData, function (data) {
        PlaceHolderElement.html(data);
        var data = document.getElementById('mdlAddEditVoicePlan');
        $('#mdlAddEditVoicePlan').modal('show')
    });
}

function OnDeleteActionClicked(id) {
    $.ajax({
        type: "POST",
        url: '/Voice/ManageVoicePlan/DeleteVoicePlan',
        data: { VoicePlanId: id },
        success: function (data) {
            const grid = new MvcGrid(document.querySelector(".mvc-grid"));
            alert('VoicePlan deleted successfully');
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
