
   
        function loadTriggerForm(botId) {
            debugger;
        $.ajax({
            url: '/WAMessage/WAChatBotFlowBuilder/GetTriggerEventAction?botId=' + botId,
            type: 'GET',
            success: function (html) {
                $('#dvTriggerEventContainer').html(html); // Show the form
            },
            error: function (xhr) {
                alert("Error loading form: " + xhr.responseText);
            }
        });
    }


    document.getElementById('toggleButton').addEventListener('click', function () {
        var myBox = document.querySelector('.mycard');
        var cardColumn = document.querySelector('.col-lg-10') || document.querySelector('.col-lg-12');
        var drawFlow = document.getElementById('drawflow');

        if (myBox.classList.contains('d-none')) {
            myBox.classList.remove('d-none');
            myBox.classList.add('d-block');
            cardColumn.classList.remove('col-lg-12');
            cardColumn.classList.add('col-lg-10');
            drawFlow.style.width = ''; // Reset to default when visible
        } else {
            myBox.classList.remove('d-block');
            myBox.classList.add('d-none');
            cardColumn.classList.remove('col-lg-10');
            cardColumn.classList.add('col-lg-12');
            drawFlow.style.width = 'calc(100vw - 103px)'; // Apply specific width when hidden
        }
    });

    
