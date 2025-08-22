
$(document).ready(function () {
    function debounce(func, delay) {
        let timer;
        return function () {
            clearTimeout(timer);
            timer = setTimeout(func, delay);
        };
    }

    function clearFieldError(fieldId) {
        $(`#${fieldId}`).removeClass('is-invalid');
        $(`#${fieldId}`).next('.field-validation-error').remove();
    }

    function showFieldError(fieldId, message) {
        clearFieldError(fieldId);
        const field = $(`#${fieldId}`);
        field.addClass('is-invalid');
        $(`<span class="text-danger field-validation-error">${message}</span>`).insertAfter(field);
    }

    // Username validation
    function checkUsername() {
        const userName = $('#UserName').val()?.trim();

        if (!userName) {
            clearFieldError('UserName');
            return;
        }

        $.ajax({
            type: "POST",
            url: '/Admin/UserManagement/CheckUsernameExists',
            data: JSON.stringify({ UserName: userName }),
            contentType: "application/json",
            success: function (response) {
                clearFieldError('UserName');
                if (response.error) {
                    showFieldError('UserName', response.error);
                } else if (response.exists) {
                    showFieldError('UserName', 'This username is already taken.');
                }
            },
            error: function () {
                console.error('Error checking username');
            }
        });
    }

    // Mobile validation
    function checkMobile() {
        const mobileNumber = $('#MobileNumber').val()?.trim();

        if (!mobileNumber) {
            clearFieldError('MobileNumber');
            return;
        }

        $.ajax({
            type: "POST",
            url: '/Admin/UserManagement/CheckMobileExists',
            data: JSON.stringify({ MobileNumber: mobileNumber }),
            contentType: "application/json",
            success: function (response) {
                clearFieldError('MobileNumber');
                if (response.error) {
                    showFieldError('MobileNumber', response.error);
                } else if (response.exists) {
                    showFieldError('MobileNumber', 'This mobile number is already registered.');
                }
            },
            error: function () {
                console.error('Error checking mobile number');
            }
        });
    }

    // Email validation
    function checkEmail() {
        const emailId = $('#EmailId').val()?.trim();

        if (!emailId) {
            clearFieldError('EmailId');
            return;
        }

        $.ajax({
            type: "POST",
            url: '/Admin/UserManagement/CheckEmailExists',
            data: JSON.stringify({ EmailId: emailId }),
            contentType: "application/json",
            success: function (response) {
                clearFieldError('EmailId');
                if (response.exists) {
                    showFieldError('EmailId', 'This email is already registered.');
                }
            },
            error: function () {
                console.error('Error checking email');
            }
        });
    }

    // Debounced functions
    const debouncedCheckUsername = debounce(checkUsername, 600);
    const debouncedCheckMobile = debounce(checkMobile, 600);
    const debouncedCheckEmail = debounce(checkEmail, 600);

    // Event bindings - each field handles its own validation
    $('#UserName').on('blur', checkUsername).on('input', debouncedCheckUsername);
    $('#MobileNumber').on('blur', checkMobile).on('input', debouncedCheckMobile);
    $('#EmailId').on('blur', checkEmail).on('input', debouncedCheckEmail);
});


document.addEventListener('DOMContentLoaded', function () {
    // Select2 for products dropdown
    $('#ddlProducts').select2({
        placeholder: "Select products",
        allowClear: true
    });

    // const passwordInput = document.getElementById('NewPassword');
    // const passwordToggleCheck = document.querySelector('.password-toggle-check');
    // const passwordIndicator = document.querySelector('.password-indicator i');

    // passwordToggleCheck.addEventListener('change', function () {
    //     if (passwordToggleCheck.checked) {
    //         passwordInput.type = 'text';
    //         passwordIndicator.classList.remove('fa-eye');
    //         passwordIndicator.classList.add('fa-eye-slash');
    //     } else {
    //         passwordInput.type = 'password';
    //         passwordIndicator.classList.remove('fa-eye-slash');
    //         passwordIndicator.classList.add('fa-eye');
    //     }
    // });

    // // Add an event listener to the label to toggle the checkbox
    // document.querySelector('.password-toggle-btn').addEventListener('click', function () {
    //     passwordToggleCheck.checked = !passwordToggleCheck.checked;
    //     passwordToggleCheck.dispatchEvent(new Event('change'));
    // });

    const password = document.getElementById("NewPassword");
    const email = document.getElementById("EmailId");
    const role = document.getElementById("RoleId");
    const products = document.getElementById("ddlProducts");

    const passwordRegex = new RegExp("^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d)(?=.*[!@@#$%^&*()_+\\-=\\[\\]{};:<>|./?,-]).{8,15}$");

    function validatePassword() {
        if (password.value && !passwordRegex.test(password.value)) {
            showError(password, "Password must be 8–15 characters, include uppercase, lowercase, number, and special character.");
        } else {
            clearError(password);
        }
    }

    function validateEmail() {
        if (email.value === "") {
            showError(email, "Please enter a valid email address.");
        } else {
            clearError(email);
        }
    }

    function validateRole() {
        if (role.value === "") {
            showError(role, "Please select an account type.");
        } else {
            clearError(role);
        }
    }

    function validateProducts() {
        if ([...products.selectedOptions].length === 0) {
            showError(products, "Please select at least one product.");
        } else {
            clearError(products);
        }
    }

    // Event listeners for interaction
    password.addEventListener("blur", validatePassword);
    password.addEventListener("input", validatePassword);

    email.addEventListener("blur", validateEmail);
    email.addEventListener("input", validateEmail);

    role.addEventListener("change", validateRole);

    products.addEventListener("change", validateProducts);
});

function showError(element, message) {
    const parent = element.closest(".mb-3") || element.parentElement;
    let errorSpan = parent.querySelector(".text-danger");

    if (!errorSpan) {
        errorSpan = document.createElement("span");
        errorSpan.className = "text-danger";
        parent.appendChild(errorSpan);
    }

    errorSpan.textContent = message;
    element.classList.add("is-invalid");
}

function clearError(element) {
    const parent = element.closest(".mb-3") || element.parentElement;
    const errorSpan = parent.querySelector(".text-danger");

    if (errorSpan) errorSpan.textContent = "";
    element.classList.remove("is-invalid");
}

function clearErrors() {
    document.querySelectorAll(".text-danger").forEach(el => el.textContent = "");
    document.querySelectorAll(".form-control").forEach(el => el.classList.remove("is-invalid"));
}