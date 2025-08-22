
function clearForm($form) {
    $form.find(':input').val('');
    $form.find(':checkbox, :radio').prop('checked', false);
}
$('#addAgent').click(function () {
    clearForm($("#AddOrEditForm"));
    $('#mdlAddEditAgent').modal('show');
});

const btnFilter = document.getElementById('btnFilter');
const btnClear = document.getElementById('btnClear');
const FilterAgentName = document.getElementById('FilterAgentName');
const FilterMobileNumber = document.getElementById('FilterMobileNumber');
const FilterUserName = document.getElementById('FilterUserName');

btnFilter.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    grid.url.searchParams.set("AgentName", FilterAgentName.value);
    grid.url.searchParams.set("MobileNumber", FilterMobileNumber.value);
    grid.url.searchParams.set("UserName", FilterUserName.value);
    grid.reload();
})
btnClear.addEventListener('click', e => {
    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
    FilterAgentName.value = "";
    FilterMobileNumber.value = "";
    FilterUserName.value = "";
    grid.url.searchParams.set("AgentName", FilterAgentName.value);
    grid.url.searchParams.set("MobileNumber", FilterMobileNumber.value);
    grid.url.searchParams.set("UserName", FilterUserName.value);
    grid.reload();
});

document.addEventListener("click", function () {
    var checkAll = document.getElementById("CheckAll");
    if (checkAll) {
        checkAll.addEventListener("change", function () {
            document.querySelectorAll("[id^='Check_']").forEach(checkbox => checkbox.checked = this.checked);
        });
    }
});


function OnEditActionClicked(id) {
    debugger;
    $('#staticBackdropLabel').text('Edit Agent');
    let formData = { AgentId: id };
    var url = '/IVR/Agents/GetAgent';

    $.get(url, formData, function (data) {
        $('#dvAddEdit').html(data);
        $('#mdlAddEditAgent').modal('show');

        var passwordInput = $('#Password');
        var hiddenPasswordInput = $('#HiddenPassword');
        passwordInput.val(hiddenPasswordInput.val()); // Set the password field value

        $('.password-toggle-check').on('change', function () {
            var isChecked = $(this).is(':checked');
            passwordInput.attr('type', isChecked ? 'text' : 'password');
        });
    });
}

$('#deleteSelected').on('click', function () {
    var selectedIds = $('.row-checkbox:checked').map(function () {
        return $(this).val();
    }).get();

    if (selectedIds.length === 0) {
        showNotification('danger', 'Please select at least one item to delete.');
        return;
    }

    Swal.fire({
        title: 'Are you sure?',
        text: 'Do you really want to delete the selected items?',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#3085d6',
        confirmButtonText: 'Yes, delete',
        cancelButtonText: 'Cancel'
    }).then((result) => {
        if (result.isConfirmed) {
            $.ajax({
                type: "DELETE",
                url: '/IVR/Agents/DeleteSelected',
                data: { agentIds: selectedIds },
                traditional: true, // important if agentIds is an array
                success: function (data) {
                    showNotification('success', data.message);
                    const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                    grid.reload();
                },
                error: function (xhr, status, error) {
                    showNotification('danger', "Error: " + error);
                }
            });
        }
    });
});

$("input[type=checkbox]").change(function () {
    if ($(this).prop("checked")) {
        $(this).val(true);
    } else {
        $(this).val(false);
    }
})

$(document).on('change', '.password-toggle-check', function () {
    var passwordInput = $(this).closest('.password-toggle').find('input[type="password"]');
    if ($(this).is(':checked')) {
        passwordInput.attr('type', 'text');
    } else {
        passwordInput.attr('type', 'password');
    }
});

document.addEventListener('DOMContentLoaded', function () {
    const passwordInput = document.getElementById('Password');
    const passwordToggleCheck = document.querySelector('.password-toggle-check');
    const passwordIndicator = document.querySelector('.password-indicator i');

    passwordToggleCheck.addEventListener('change', function () {
        if (passwordToggleCheck.checked) {
            passwordInput.type = 'text';
            passwordIndicator.classList.remove('fa-eye');
            passwordIndicator.classList.add('fa-eye-slash');
        } else {
            passwordInput.type = 'password';
            passwordIndicator.classList.remove('fa-eye-slash');
            passwordIndicator.classList.add('fa-eye');
        }
    });

    document.querySelector('.password-toggle-btn').addEventListener('click', function () {
        passwordToggleCheck.checked = !passwordToggleCheck.checked;
        passwordToggleCheck.dispatchEvent(new Event('change'));
    });
});

