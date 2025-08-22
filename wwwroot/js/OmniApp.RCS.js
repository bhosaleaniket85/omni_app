OmniApp.RCS = new function () {
    this.Searchbtn = function () {
        var userName = $('#Username').val();
        if (userName != "") {
            url = "/RCSMessage/RCSUserManagement/GetSearchedUserName";
            $.post(url,
                { userName: userName },
                function (response) {
                    if (response.userName == "" || response.userName == null || response.userName == undefined) {
                        $('#divCard').hide();
                        alert("User " + response.userName + " not found.");
                        location.reload(true);
                    }
                    else {
                        var card = $('#divCard').show();
                        DisplayPanel('Profile');
                        $('.nav-tabs a').removeClass('show active'); // Hide all tab content
                        $('#Profile-tab').addClass('active'); // Show the selected tab content
                    }
                }
            );
        }
        else {
            $('#divCard').hide();
            alert("User not found.");
        }
    };
    function DisplayPanel(tabName) {
        url = "/RCSMessage/RCSUserManagement/ChangePanel";
        let formData = {
            tabName: tabName
        };
        $.get(url, formData, function (data) {
            $('#DivContent').html(data);
            const existingGrid = document.querySelector(".mvc-grid");
            if (existingGrid) {
                existingGrid.innerHTML = ''; // Clear the existing grid HTML
                const grid = new MvcGrid(document.querySelector(".mvc-grid"));
                grid.reload();
            }
        }).fail(function (error) {
            alert('Error : ' + error.responseText)
        });
    }
  
    this.Add = function () {
        $(".preloader").show();

        $.ajax({
            type: "GET",
            url: "/RCSMessage/RCSUserManagement/_AddUser",
            success: function (data) {
                $(".preloader").hide();
                $("#dvAddEditUser").html(data);
                $("#myModel").modal('show');

                // Initialize password toggle after modal content is loaded
                initializePasswordToggle();
            },
            error: function () {
                $(".preloader").hide();
                alert("Error loading user details.");
            }
        });
    };

    function initializePasswordToggle() {
        $(".password-indicator").click(function () {
            let icon = $(this).find("i");
            let passwordInput = $(this).closest(".password-toggle").find("input");

            if (icon.hasClass("fa-eye")) {
                icon.removeClass("fa-eye").addClass("fa-eye-slash");
                passwordInput.attr("type", "text");
            } else {
                icon.removeClass("fa-eye-slash").addClass("fa-eye");
                passwordInput.attr("type", "password");
            }
        });
    }

    //this.SaveUser = function () {
    //    if ($("#AddForm").valid()) {
    //        $(".preloader").show();
    //        var formdata = $("#AddForm").serialize();
    //        $.ajax({
    //            type: "Post",
    //            url: "/RCSMessage/RCSUserManagement/SaveUser",
    //            data: formdata,
    //            success: function (response) {
    //                $(".preloader").hide();
    //                alert("Agent saved successfully!");
    //                $("#myModel").modal("hide");
    //            },
    //            error: function () {
    //                $(".preloader").hide();
    //                alert("Error saving agent details.");
    //            }
    //        })
    //    }
    //}
    this.SaveUser = function () {
        $(".preloader").show();
        var formdata = $("#AddForm").serialize();

        $.ajax({
            type: "POST",
            url: "/RCSMessage/RCSUserManagement/SaveUser",
            data: formdata,
            success: function (response) {
                $(".preloader").hide();
                alert("Agent saved successfully!");
                $("#myModel").modal("hide");
            },
        });
    };

}