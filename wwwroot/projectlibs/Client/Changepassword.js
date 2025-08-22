document.addEventListener('DOMContentLoaded', function () {
    const passwordToggleIndicator = document.querySelector('.password-indicator');
    const passwordInput = document.getElementById('txtNewPassword');
    const passwordToggleIcon = passwordToggleIndicator.querySelector('i');

    passwordToggleIndicator.addEventListener('click', function () {
        if (passwordInput.type === 'password') {
            passwordInput.type = 'text';
            passwordToggleIcon.classList.remove('fa-eye');
            passwordToggleIcon.classList.add('fa-eye-slash');
        } else {
            passwordInput.type = 'password';
            passwordToggleIcon.classList.remove('fa-eye-slash');
            passwordToggleIcon.classList.add('fa-eye');
        }
    });
});
