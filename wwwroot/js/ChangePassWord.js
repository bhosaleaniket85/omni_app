
    document.addEventListener('DOMContentLoaded', function () {
        let state = false;
        let password = document.getElementById("txtNewPassword");
        let passwordStrength = document.getElementById("password-strength");
        let resultText = document.getElementById("result");
        let lowUpperCase = document.querySelector(".low-upper-case i");
        let number = document.querySelector(".one-number i");
        let specialChar = document.querySelector(".one-special-char i");
        let eightChar = document.querySelector(".eight-character i");
        let popover = document.getElementById("popover-password");

        password.addEventListener("keyup", function () {
            popover.style.display = "block"; // Corrected syntax
            let pass = password.value;
            checkStrength(pass);
        });


        function checkStrength(password) {
            let strength = 0;

            // If password contains both lower and uppercase characters
            if (password.match(/([a-z].*[A-Z])|([A-Z].*[a-z])/)) {
                strength += 1;
                lowUpperCase.classList.remove('fa-circle');
                lowUpperCase.classList.add('fa-check');
            } else {
                lowUpperCase.classList.add('fa-circle');
                lowUpperCase.classList.remove('fa-check');
            }

            // If it has numbers and characters
            if (password.match(/([0-9])/)) {
                strength += 1;
                number.classList.remove('fa-circle');
                number.classList.add('fa-check');
            } else {
                number.classList.add('fa-circle');
                number.classList.remove('fa-check');
            }

            // If it has one special character
            if (password.match(/([!,%,&,#,$,^,*,?,_,~,@])/)) {
                strength += 1;
                specialChar.classList.remove('fa-circle');
                specialChar.classList.add('fa-check');
            } else {
                specialChar.classList.add('fa-circle');
                specialChar.classList.remove('fa-check');
            }

            // If password is greater than 7
            if (password.length > 7) {
                strength += 1;
                eightChar.classList.remove('fa-circle');
                eightChar.classList.add('fa-check');
            } else {
                eightChar.classList.add('fa-circle');
                eightChar.classList.remove('fa-check');
            }

            // Update the password strength bar
            if (strength < 2) {

                passwordStrength.classList.remove('progress-bar-warning');
                passwordStrength.classList.remove('progress-bar-success');
                passwordStrength.classList.add('progress-bar-danger');
                passwordStrength.style.width = '25%';
                resultText.textContent = "Weak";
            } else if (strength == 2) {
                passwordStrength.classList.remove('progress-bar-success');
                passwordStrength.classList.remove('progress-bar-danger');
                passwordStrength.classList.add('progress-bar-warning');
                passwordStrength.style.width = '60%';
                resultText.textContent = "Medium";
            } else if (strength == 4) {
                passwordStrength.classList.remove('progress-bar-warning');
                passwordStrength.classList.remove('progress-bar-danger');
                passwordStrength.classList.add('progress-bar-success');
                passwordStrength.style.width = '100%';
                resultText.textContent = "Strong";
            }
        }

        document.getElementById('txtRetypePassword').addEventListener('keyup', function () {
            var newPassword = password.value;
            var retypePassword = this.value;
            var retryPasswordError = document.getElementById('spanRetryPasswordError');

            if (newPassword !== retypePassword) {
                retryPasswordError.style.visibility = 'visible';
            } else {
                retryPasswordError.style.visibility = 'visible';
                spanRetryPasswordError.innerHTML = "<span class='text-info' >Passwords is match <i class='fa-solid fa-circle-check'></i></span> ";
            }
        });
    });
