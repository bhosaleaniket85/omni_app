//window.addEventListener("DOMContentLoaded", () => {
//    document.getElementById("toggle").addEventListener("click", () => {
//
//        const sidebarEl = document.getElementsByClassName("sidebar")[0];
//        sidebarEl.classList.toggle("isHidden");
//        document.getElementById("toggle").innerHTML = sidebarEl.classList.contains("isHidden") ? "Show Sidebar" : "Hide Sidebar";
//    });
//});

var offCanEventAction = document.getElementById('offCanEventAction');
let offcanvasEl = $("#offCanEventAction");
let offcanvasAllowClose = false;
offcanvasEl.find("button, a").on("click", () => {
    offcanvasAllowClose = true;

});
offcanvasEl.on("hide.bs.offcanvas", (ev) => {
    if (offcanvasAllowClose) return;
    ev.preventDefault();
});


try {
    MicroModal.init({
        awaitCloseAnimation: true,
        onShow: function (modal) {
            // do something when modal opens
        },
        onClose: function (modal) {
            // do something when modal closes
        }
    });
}
catch (e) {
    console.log('micromodal error: ', e);
}

var mobile_item_selec = '';
var mobile_last_move = null;
var transform = '';
var editor = "";
var gNodeId = 0;
//var parentNodeId = 1;
var startConnectionJson = "";
var flowChat = {
    init: function () {
        var id = document.getElementById("drawflow");
        var editor1 = new Drawflow(id);
        editor1.reroute = true;
        editor1.reroute_fix_curvature = true;
        editor1.force_first_input = false;
        exportdata = $("input[name=_flowdata]").val();
        //exportdata = $("#_flowdata").val();
        //if(exportdata != ''){
        //editor.drawflow = JSON.parse(exportdata);
        //}
        //const idMinimap = document.getElementById("minimap");
        //const zoom = 0.15;
        //const minimap = new DrawflowMinimap(idMinimap, editor, zoom);

        //editor1.curvature = 0;
        //editor1.reroute_curvature_start_end = 0;
        //editor1.reroute_curvature = 0;
        //editor1.createCurvature = function (start_pos_x, start_pos_y, end_pos_x, end_pos_y, curvature_value) {
        //    var center_x = ((end_pos_x - start_pos_x) / 2) + start_pos_x;
        //    return ' M ' + start_pos_x + ' ' + start_pos_y + ' L ' + center_x + ' ' + start_pos_y + ' L ' + center_x + ' ' + end_pos_y + ' L ' + end_pos_x + ' ' + end_pos_y;
        //}
        editor1.createCurvature = function (start_pos_x, start_pos_y, end_pos_x, end_pos_y, curvature_value, type) {
            var line_x = start_pos_x;
            var line_y = start_pos_y;
            var x = end_pos_x;
            var y = end_pos_y;
            var curvature = curvature_value;
            //type openclose open close other
            switch (type) {
                case 'open':
                    if (start_pos_x >= end_pos_x) {
                        var hx1 = line_x + Math.abs(x - line_x) * curvature;
                        var hx2 = x - Math.abs(x - line_x) * (curvature * -1);
                    } else {
                        var hx1 = line_x + Math.abs(x - line_x) * curvature;
                        var hx2 = x - Math.abs(x - line_x) * curvature;
                    }
                    return ' M ' + line_x + ' ' + line_y + ' C ' + hx1 + ' ' + line_y + ' ' + hx2 + ' ' + y + ' ' + x + '  ' + y;

                    break
                case 'close':
                    if (start_pos_x >= end_pos_x) {
                        var hx1 = line_x + Math.abs(x - line_x) * (curvature * -1);
                        var hx2 = x - Math.abs(x - line_x) * curvature;
                    } else {
                        var hx1 = line_x + Math.abs(x - line_x) * curvature;
                        var hx2 = x - Math.abs(x - line_x) * curvature;
                    }                                                                                                                  //M0 75H10L5 80L0 75Z

                    return ' M ' + line_x + ' ' + line_y + ' C ' + hx1 + ' ' + line_y + ' ' + hx2 + ' ' + y + ' ' + x + '  ' + y + ' M ' + (x - 11) + ' ' + y + ' L' + (x - 20) + ' ' + (y - 5) + '  L' + (x - 20) + ' ' + (y + 5) + 'Z';
                    break;
                case 'other':
                    if (start_pos_x >= end_pos_x) {
                        var hx1 = line_x + Math.abs(x - line_x) * (curvature * -1);
                        var hx2 = x - Math.abs(x - line_x) * (curvature * -1);
                    } else {
                        var hx1 = line_x + Math.abs(x - line_x) * curvature;
                        var hx2 = x - Math.abs(x - line_x) * curvature;
                    }
                    return ' M ' + line_x + ' ' + line_y + ' C ' + hx1 + ' ' + line_y + ' ' + hx2 + ' ' + y + ' ' + x + '  ' + y;
                    break;
                default:

                    var hx1 = line_x + Math.abs(x - line_x) * curvature;
                    var hx2 = x - Math.abs(x - line_x) * curvature;

                    //return ' M '+ line_x +' '+ line_y +' C '+ hx1 +' '+ line_y +' '+ hx2 +' ' + y +' ' + x +'  ' + y;
                    return ' M ' + line_x + ' ' + line_y + ' C ' + hx1 + ' ' + line_y + ' ' + hx2 + ' ' + y + ' ' + x + '  ' + y + ' M ' + (x - 11) + ' ' + y + ' L' + (x - 20) + ' ' + (y - 5) + '  L' + (x - 20) + ' ' + (y + 5) + 'Z';
            }

        }

        editor1.start();


        editor1.zoom_out();
        editor1.zoom_out();
        editor1.zoom_out();
        editor1.zoom_out();
        editor = editor1;

        var elements = document.getElementsByClassName('drag-drawflow');
        for (var i = 0; i < elements.length; i++) {
            elements[i].addEventListener('touchend', flowChat.drop, false);
            elements[i].addEventListener('touchmove', flowChat.positionMobile, false);
            elements[i].addEventListener('touchstart', flowChat.drag, false);
        }

        if (this.isNotEmptyOrNull(exportdata)) {
            editor.import(JSON.parse(exportdata));
        }
        else {
            debugger;
           flowChat.loadBotFlow();
        }

        flowChat.nodeSelected();
        flowChat.nodeUnselected();
        flowChat.nodeRemoved();
        flowChat.nodeCreated();
        flowChat.connectionCreated();
        flowChat.connectionRemoved();
        flowChat.nodeMoved();
        flowChat.zoom();
        flowChat.translate();
        flowChat.addReroute();
        flowChat.removeReroute();
        $(".close-switcher").on("click", function () {
            $("#drawflow-right-panel").empty();
            $(".switcher-wrapper").removeClass("switcher-toggled");
        });
        //RIGHT CLICK EVENT HANDLER
        flowChat.connectionStart();
        flowChat.showRightClickMenu();
        flowChat.hideRightClickMenu();
        flowChat.ifRightMenuClick();
        $('.drawflow').bind('mousewheel', function (e) {
            if (e.originalEvent.wheelDelta / 120 > 0) {
                //console.log('scrolling up !');
                editor.zoom_out();
            }
            else {
                //console.log('scrolling down !');
                editor.zoom_in();
            }
        });
        if (exportdata != '') {
            flowChat.applyEvent();
        }
        //$(".drawflow").css("transform","translate(999px, 557px) scale(0.7)");
    },
    onNewEventClick: function () {
        //var botId = $("#botid").val();
        var botId =getUrlVars()["id"].replace('#', '');
        $('#dvControlFlow').html("<h3>Please wait...</h3>");
        $.ajax({
            type: "GET",
            url: "/WAMessage/WAChatBotFlowBuilder/GetTriggerEventAction?botId=" + botId,
            data: '',
            dataType: "html",
            success: function (response) {
                var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                bsOffcanvas.show()
                //offCanEventAction.show();
                $('#offcanvasLabel').html("Whatsapp Event Keyword");
                $('#dvControlFlow').html(response);
            },
            failure: function (response) {
                //alert(response.responseText);
            },
            error: function (xhr, ajaxOptions, thrownError) {
                //OpenDialogBox(id, PostBackData, RCSFlowId, parentId);
            }
        });
        //MicroModal.show('mdlNewEvent'); // [1]
        //MicroModal.close('modal-id'); // [2]
    },
    //ajaxCall: function (url, data, type, async = false) {
    //    return $.ajax({
    //        url: url,
    //        type: type ? type : 'GET',
    //        data: data,
    //        async: async,
    //        contentType: 'application/json'
    //    });
    //},
    
    ajaxCall: function (url, data, method) {
        return $.ajax({
            url: url,
            type: method,
            data: data,
            contentType: 'application/json', // 👈 Very Important
            dataType: 'json' // 👈 So response parses as JSON
        });
    },
    loadBotFlow: function () {
        var botId = getUrlVars()["id"].replace('#', '');
        //var obj = { botId: parseInt(botId) };
        debugger;
        this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetChatBotFlow?botId=' + botId, 'GET')
            .done(function (bot) {
                console.log("✅ Response from server:", bot);

                if (bot != null && bot != undefined) {
                    var welcomeTriggerKeyword = "No trigger message configured please configure any.";
                    if (flowChat.isNotEmptyOrNull(bot.TriggerKeywords)) {
                        welcomeTriggerKeyword = "On Message contains like : " + bot.TriggerKeywords.replaceAll("|", ", ");
                    }
                    var welcomeNodeHtml = flowChat.getWelcomeNode(welcomeTriggerKeyword);
                    flowChat.addNodeToDrawFlow("Welcome_trigger", 140, 220, welcomeNodeHtml, 0);
                }
            })
            .fail(function (error, status, log) {
                console.error("❌ AJAX fail", error.responseText);
            });
    }
,

    //getWelcomeNode: function (triggerMessage) {
    //    //$('#dvBotTriggerKeywords').html("On Message contains like : " + bot.TriggerKeywords.replaceAll("|", ", "));
    //    //    return '<div id="dvWelcomeMessageBox"><input id="NodeId" name="NodeId" type="hidden" value="{{_nodeid_}}"><div class="title-box"><i class="fa-solid fa-flag-checkered"></i><span> Initiate When</span></div><div class="box"><div class="message"> <p id="">This is an event that Initiate your bot. <div id="dvBotTriggerKeywords" class="myCustomDiv">' + triggerMessage + '</div> Click to add/edit action.</p></div><div class="button-contents"><div class="d-grid mx-auto"><button id="btnNewEvent" class="btn btn btn-secondary" onclick="flowChat.onNewEventClick()" type="button"> On Event</button></div></div></div></div>';
    //}

     getWelcomeNode: function (triggerMessage) {
    return `
<div id="dvWelcomeMessageBox" class="flow-node start-node shadow position-relative rounded-4 border border-success bg-white" style="max-width: 320px;">

    <input id="NodeId" name="NodeId" type="hidden" value="{{_nodeid_}}">

    <!-- Top Header with WhatsApp Icon -->
    <div class="node-header bg-success text-white d-flex align-items-center px-3 py-2 rounded-top">
        <img src="/images/startupicon.png" class="me-2" style="height: 20px;" />
        <strong>Start Trigger</strong>
    </div>

    <!-- Animated WhatsApp Icon -->
    <div class="text-center p-3" >
        <img src="/images/whatsapp.gif" alt="whatsapp" class="img-fluid" style="height: 90px;" />
    </div>

    <!-- Info Message -->
    <div class="px-3 pb-3">
        <div class="message">
            <div class="rounded shadow-sm d-flex align-items-center p-2 bg-light border-start border-4 border-success">
                <i class="fa-solid fa-robot text-success me-2"></i>
                <span>This is the starting point of your chatbot flow.</span>
            </div>

            <!-- Trigger Message Box -->
            <div id="dvBotTriggerKeywords" class="mt-3 p-2 border rounded bg-success bg-opacity-10 text-dark">
                ${triggerMessage}
            </div>

            <div class="mt-2  small">
                Tap below to add or edit event action.
            </div>
        </div>

        <!-- On Event Button -->
        <div class="d-grid mt-3">
            <button id="btnNewEvent" class="btn btn-outline-primary btn-sm" onclick="flowChat.onNewEventClick()" type="button">
                <i class="fa-solid fa-bolt"></i> &nbsp; On Event
            </button>
        </div>
    </div>
</div>`;


      
    },
    isNotEmptyOrNull: function (value) {
        if (value) {
            return true;
        }
        return false;
    },
    nodeCreated: function () {
        editor.on('nodeCreated', function (id) {
            debugger;
            //console.log("Node created " + id);
            //create new entry in db for new node first
            gNodeId = id;
            var nodeId = id;
            var parentNodeId = startConnectionJson.output_id;
            var connection = editor.getNodeFromId(id);
            var name = connection.name;
            var botType = 0;
            switch (name) {
                case 'sendAMessage': botType = 1; break;
                case 'askQuestionButton': botType = 3; break;
                case 'ctaButton': botType = 7; break;
                case 'setMultiList': botType = 6; break;
                case 'setWebhook': botType = 5; break;
                case 'exportToGoogleSheet': botType = 8; break;
                case 'sendAgentNotification': botType = 9; break;
                case 'askQuestionMessage': botType = 10; break;
                case 'sendFlowMessage': botType = 11; break;
                case 'sendWhatsappTemplate': botType = 12; break;
            }

           

            var requestNodeId = $('#parentId_' + id).val(startConnectionJson.output_id);
            var botId =getUrlVars()["id"].replace('#', '');
            $.ajaxSetup({ async: false });
            $.get("/WAMessage/WAChatBotFlowBuilder/CreateConnectionNode?botId=" + parseInt(botId) + "&nodeId=" + nodeId + "&parentNodeId=" + parentNodeId + "&flowType=" + parseInt(botType), function (data) {
                if (startConnectionJson != '') {
                    if ($("#node-" + id + " .input_1").html() != undefined) {
                        editor.addConnection(startConnectionJson.output_id, id, startConnectionJson.output_class, 'input_1');
                        // editor.updateConnectionNodes(`node-${id}`);
                    }
                    else {
                        startConnectionJson = "";
                    }
                }

            });
            flowChat.Export();


           
            flowChat.applyEvent(id);
        })
    },
    applyEvent: function (id) {
        //console.log(id);
        if (id != undefined) {
            $("#node-" + id).on('mouseover', function () {
                $("#node-" + id + " .shortMenu").show();
            })
            $("#node-" + id).on('mouseout', function () {
                $("#node-" + id + " .shortMenu").hide();
            })
        }
        else {
            $(".drawflow-node").each(function () {
                var nodeid = $(this).attr("id");
                $("#" + nodeid).on('mouseover', function () {
                    $("#" + nodeid + " .shortMenu").show();
                })
                $("#" + nodeid).on('mouseout', function () {
                    $("#" + nodeid + " .shortMenu").hide();
                })
            })
        }
    },
    getUniqueId: function () {
        // Math.random should be unique because of its seeding algorithm.
        // Convert it to base 36 (numbers + letters), and grab the first 9 characters
        // after the decimal.
        return '_' + Math.random().toString(36).substr(2, 9);
    },
    nodeRemoved: function () {
        editor.on('nodeRemoved', function (id) {
            console.log("Node removed " + id);
            flowChat.deleteNode(id);
        })
    },
    nodeSelected: function () {
        editor.on('nodeSelected', function (id) {
            console.log("Node selected " + id);
            gNodeId = id;
            $(".connection > .main-path").removeClass("boldConnections");
            //$(".node_in_node-" + id + " > .main-path").addClass("boldConnections");
            //$(".node_out_node-" + id + " > .main-path").addClass("boldConnections");
        })
    },
    nodeUnselected: function () {
        editor.on('nodeUnselected', function (id) {
            console.log("Node nodeUnselected " + id);
            //gNodeId = id;
            $(".connection > .main-path").removeClass("boldConnections");
        })
    },
    connectionCreated: function () {
        editor.on('connectionCreated', function (connection) {
            //console.log('Connection created');
            //console.log(connection.input_id);
           
            var requestNodeId = $('#parentId_' + connection.input_id).val(startConnectionJson.output_id);
            editor.updateConnectionNodes('node-' + connection.input_id);
            var fromNodeId = connection.output_id;
            var toNodeId = connection.input_id;
            var fromOptionId = connection.output_class;
            var toOptionId = connection.input_class;

            $('#FromNodeId').val(fromNodeId);
            $('#ToNodeId').val(toNodeId);
            $('#FromOptionId').val(fromOptionId);
            $('#ToOptionId').val(toOptionId);

            var botId =getUrlVars()["id"].replace('#', '');
            if (fromNodeId != '' && toNodeId != '' && fromOptionId != '' && toOptionId != '') {
                $.ajaxSetup({ async: false });
                $.get("/WAMessage/WAChatBotFlowBuilder/CreateConnection?botId=" + botId + "&fromNodeId=" + fromNodeId + "&toNodeId=" + toNodeId + "&fromOptionId=" + fromOptionId + "&toOptionId=" + toOptionId, function (data) {
                    flowChat.UpdateFlowData();
                })
            }
            else {
                editor.removeSingleConnection(fromNodeId, toNodeId, fromOptionId, toOptionId);
                getErrorMessage("Something went wrong, please refresh the window and try again");
            }

        })
    },
    connectionRemoved: function () {
        editor.on('connectionRemoved', function (connection) {
            console.log('Connection removed');
            //console.log(connection);
            var fromNodeId = connection.output_id;
            var toNodeId = connection.input_id;
            var fromOptionId = connection.output_class;
            var toOptionId = connection.input_class;
            var flowId = $("#_hflowid").val();
            $.ajaxSetup({ async: false });
            $.get("/delete-connection?flowid=" + flowId + "&fromNodeId=" + fromNodeId + "&toNodeId=" + toNodeId + "&fromOptionId=" + fromOptionId + "&toOptionId=" + toOptionId, function (data) {
                if (data.trim() == true) {
                    if ($("#_recordId").val() == undefined) {
                        flowChat.Export();
                    }
                }
                else {
                    ;//getErrorMessage("Something went wrong");
                }
            });
        })
    },
    nodeMoved: function () {
        editor.on('nodeMoved', function (id) {
            //console.log("Node moved " + id);
        })
    },
    zoom: function () {
        editor.on('zoom', function (zoom) {
            //console.log('Zoom level ' + zoom);
        })
    },
    translate: function () {
        editor.on('translate', function (position) {
            //console.log('Translate x:' + position.x + ' y:'+ position.y);
        })
    },
    addReroute: function () {
        editor.on('addReroute', function (id) {
            console.log("Reroute added " + id);
        })
    },
    removeReroute: function () {
        editor.on('removeReroute', function (id) {
            console.log("Reroute removed " + id);
        })
    },
    positionMobile: function (ev) {
        mobile_last_move = ev;
    },
    allowDrop: function (ev) {
        ev.preventDefault();
    },
    drag: function (ev) {
        startConnectionJson = "";
        if (ev.type === "touchstart") {
            mobile_item_selec = ev.target.closest(".drag-drawflow").getAttribute('data-node');
        } else {
            ev.dataTransfer.setData("node", ev.target.getAttribute('data-node'));
        }
    },
    drop: function (ev) {
        if (ev.type === "touchend") {
            var parentdrawflow = document.elementFromPoint(mobile_last_move.touches[0].clientX, mobile_last_move.touches[0].clientY).closest("#drawflow");
            if (parentdrawflow != null) {
                flowChat.addNodeToDrawFlow(mobile_item_selec, mobile_last_move.touches[0].clientX, mobile_last_move.touches[0].clientY);
            }
            mobile_item_selec = '';
        } else {
            ev.preventDefault();
            var data = ev.dataTransfer.getData("node");
            flowChat.addNodeToDrawFlow(data, ev.clientX, ev.clientY);
        }

    },
    onFlowAddEdit: function (flowAction, pos_x, pos_y, input = 0, output = 1) {
       
        if (editor.editor_mode === 'fixed') {
            return false;
        }
        pos_x = pos_x * (editor.precanvas.clientWidth / (editor.precanvas.clientWidth * editor.zoom)) - (editor.precanvas.getBoundingClientRect().x * (editor.precanvas.clientWidth / (editor.precanvas.clientWidth * editor.zoom)));
        pos_y = pos_y * (editor.precanvas.clientHeight / (editor.precanvas.clientHeight * editor.zoom)) - (editor.precanvas.getBoundingClientRect().y * (editor.precanvas.clientHeight / (editor.precanvas.clientHeight * editor.zoom)));
        //set t=1 for outputnode and n=1 for inputnode
        debugger;
        switch (flowAction) {
            
            case 'sendAMessage':
                debugger;
                var botId =getUrlVars()["id"].replace('#', '');
                var sendAMessage = `<div id="dvSendMessageBox_{{_nodeid_}}"><div class="title-box sendAMessage"><i class="fas fa-envelope"></i>&nbsp;&nbsp;Messages
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'1')" class="btn"><i class="fa fa-edit me-0" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash me-0" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxItems_{{_nodeid_}}" class="box"></div></div>`;
                var nodeId = editor.addNode('sendAMessage', input, output, pos_x, pos_y, 'sendAMessage', {}, sendAMessage);
                //this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=1&botId=" + botId, "", 'GET', true).done(function (bot) {
                $.get("/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=1&botId=" + botId, function (bot) {
                    debugger;
                var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                    bsOffcanvas.show()
                    //offCanEventAction.show();
                    $('#offcanvasLabel').html("Send Message");
                    $('#dvControlFlow').html(bot);
                    flowChat.Export();
                }).fail(function (error, status, log) {
                    if (error.status == 200) {
                      
                    }
                });
                //flowChat.addNodeToDrawFlow('sendAMessage', pos_x, pos_y, sendAMessage, input, output);
                //global event handling while creating node
                flowChat.applyEvent(nodeId);
                break;
            case 'sendFlowMessage':
                var botId =getUrlVars()["id"].replace('#', '');
                var sendFlowMessage = `<div id="dvSendFlowMessageBox_{{_nodeid_}}"><div class="title-box"><i class="bx bx-message-square-detail font-13"></i>&nbsp;Flow Messages
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'11')" class="btn"><i class="fa fa-edit me-0" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash me-0" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxItems_{{_nodeid_}}" class="box"></div>
                                    <div id="dvBoxFlowButtonButton_{{_nodeid_}}" class="box"></div></div></div>`;

                var nodeId = editor.addNode('sendFlowMessage', input, output, pos_x, pos_y, 'sendFlowMessage', {}, sendFlowMessage);
                this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=11&botId=" + botId, "", 'GET', true).done(function (bot) {
                    var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                    bsOffcanvas.show()
                    $('#offcanvasLabel').html("Send Flow Message");
                    $('#dvControlFlow').html(bot);
                    flowChat.Export();

                }).fail(function (error, status, log) {
                    if (error.status == 200) {

                    }
                });
                flowChat.applyEvent(nodeId);
                break;
            case 'askQuestionMessage':
                debugger;
                var botId =getUrlVars()["id"].replace('#', '');
                var askQuestionMessage = `<div id="askQuestionMessage_{{_nodeid_}}"><div class="title-box askQuestionMessage"><i class="fas fa-question-circle"></i>&nbsp;&nbsp;Question Messages
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example1">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'10')" class="btn"><i class="fa fa-edit me-0" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash me-0" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxItems_{{_nodeid_}}" class="box"></div></div>`;
                var nodeId = editor.addNode('askQuestionMessage', input, output, pos_x, pos_y, 'askQuestionMessage', {}, askQuestionMessage);
                debugger;
                //this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=10&botId=" + botId, "", 'GET', true).done(function (bot) {
                $.get("/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=10&botId=" + botId, function (bot) {

                var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                    bsOffcanvas.show()
                    //offCanEventAction.show();
                    $('#offcanvasLabel').html("Send Message");
                    $('#dvControlFlow').html(bot);
                    flowChat.Export();
                  
                }).fail(function (error, status, log) {
                    if (error.status == 200) {
                        
                    }
                });
                flowChat.applyEvent(nodeId);
                break;
            case 'askQuestionButton':
                var botId =getUrlVars()["id"].replace('#', '');
                var askQuestionHtml = `<div id="dvaskQuestion_{{_nodeid_}}"><div class="title-box"><i class="bx bx-message-square-detail font-13"></i>&nbsp;Ask A Question
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'3')" class="btn"><i class="fa fa-edit me-0" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash me-0" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxQuetionOptions_{{_nodeid_}}" class="boxNodeContent"></div>
                                    <div id="dvBoxQuetionOptionsButton_{{_nodeid_}}" class="box"></div></div>
                                    </div>`;
                output = 0;
                var nodeId = editor.addNode('askQuestionButton', input, output, pos_x, pos_y, 'nodeOutputButton', {}, askQuestionHtml);
                this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=3&botId=" + botId, "", 'GET', true).done(function (bot) {
                    debugger;
                    var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                    bsOffcanvas.show()
                    $('#offcanvasLabel').html("Quick Question");
                    $('#dvControlFlow').html(bot);
                    flowChat.Export();
                }).fail(function (error, status, log) {
                   
                });
                flowChat.applyEvent(nodeId);
                break;
            case 'setWebhook':
               
                var botId =getUrlVars()["id"].replace('#', '');
                var askQuestionHtml = `<div id="dvWebhookConfig_{{_nodeid_}}"><div class="title-box"><i class="bx bx-message-square-detail font-13"></i>&nbsp;Webhook Config
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'5')" class="btn"><i class="fa fa-edit me-0" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash me-0" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxWebhookConfig_{{_nodeid_}}" class="boxNodeContent"></div>
                                    <div id="dvBoxWebhookConfigButton_{{_nodeid_}}" class="box"></div></div>
                                    </div>`;
                output = 0;
                var nodeId = editor.addNode('setWebhook', input, output, pos_x, pos_y, 'nodeOutputButton', {}, askQuestionHtml);
                this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=5&botId=" + botId, "", 'GET', true).done(function (bot) {
                   
                    var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                    bsOffcanvas.show()
                    $('#offcanvasLabel').html("Webhook Config");
                    $('#dvControlFlow').html(bot);
                    flowChat.Export();
                }).fail(function (error, status, log) {
                   
                });
                flowChat.applyEvent(nodeId);

  break;
            case 'setMultiList':
                debugger;
                var botId =getUrlVars()["id"].replace('#', '');
                var setMultiListHtml = `<div id="dvsetMultiList_{{_nodeid_}}"><div class="title-box setMultiList"><i class="fas fa-list-check"></i>&nbsp; &nbsp;Multi-List
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'6')" class="btn"><i class="fa fa-edit me-0" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash me-0" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxMultiList_{{_nodeid_}}" class="boxNodeContent"></div>
                                    <div id="dvBoxMultiListButton_{{_nodeid_}}" class="box"></div></div>
                                    </div>`;
                output = 0;
                var nodeId = editor.addNode('setMultiList', input, output, pos_x, pos_y, 'nodeOutputButton', {}, setMultiListHtml);
                //this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=6&botId=" + botId, "", 'GET', true).done(function (bot) {
                $.get("/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=6&botId=" + botId, function (bot) {
                debugger;
                    var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                    bsOffcanvas.show()
                    $('#offcanvasLabel').html("Multi List");
                    $('#dvControlFlow').html(bot);
                    flowChat.Export();
                }).fail(function (error, status, log) {
                   
                });
                flowChat.applyEvent(nodeId);
                break;
            case 'exportToGoogleSheet':
                var botId =getUrlVars()["id"].replace('#', '');
                var exportToGoogleSheetHtml = `<div id="dvexportToGoogleSheet_{{_nodeid_}}"><div class="title-box"><i class="bx bx-message-square-detail font-13"></i>&nbsp;Export Variable To GoogleSheet
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'8')" class="btn"><i class="fa fa-edit me-0" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash me-0" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxexportToGoogleSheet_{{_nodeid_}}" class="boxNodeContent"></div>
                                    <div id="dvBoxexportToGoogleSheetButton_{{_nodeid_}}" class="box"></div></div>
                                    </div>`;
                output = 0;
                var nodeId = editor.addNode('exportToGoogleSheet', input, output, pos_x, pos_y, 'nodeOutputButton', {}, exportToGoogleSheetHtml);
                this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=8&botId=" + botId, "", 'GET', true).done(function (bot) {

                    var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                    bsOffcanvas.show()
                    $('#offcanvasLabel').html("Export To GoogleSheet");
                    $('#dvControlFlow').html(bot);
                    flowChat.Export();
                }).fail(function (error, status, log) {

                });
                flowChat.applyEvent(nodeId);
                break;
            case 'ctaButton':
               
                var botId =getUrlVars()["id"].replace('#', '');
                var ctaButtonHtml = `<div id="dvctaButton_{{_nodeid_}}"><div class="title-box"><i class="bx bx-message-square-detail font-13"></i>&nbsp;Action Button
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'7')" class="btn"><i class="fa fa-edit me-0" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash me-0" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxClickToAction_{{_nodeid_}}" class="boxNodeContent"></div>
                                    <div id="dvBoxCTAButton_{{_nodeid_}}" class="box"></div></div>
                                    </div>`;
                output = 0;
                var nodeId = editor.addNode('ctaButton', input, output, pos_x, pos_y, 'nodeOutputButton', {}, ctaButtonHtml);
                this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=7&botId=" + botId, "", 'GET', true).done(function (bot) {
                   
                    var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                    bsOffcanvas.show()
                    $('#offcanvasLabel').html("ActionButton");
                    $('#dvControlFlow').html(bot);
                    flowChat.Export();
                }).fail(function (error, status, log) {
                   
                });
                flowChat.applyEvent(nodeId);
                break;

            case 'setCondition':
                var id = flowChat.getUniqueId();
                var setCondition = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowChat.showConditionForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
					<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowChat.copyNode(this.id,'setCondition')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowChat.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bx-vector font-13"></i>&nbsp;Condition</div>
                    <div class="box">This is a condition content</div>
                </div>
                `
                editor.addNode('setCondition', input, 2, pos_x, pos_y, 'setCondition', {}, setCondition);
                break;
            case 'setMultiCondition':
                var id = flowChat.getUniqueId();
                var setMultiCondition = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowChat.showMultiConditionForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
					<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowChat.copyNode(this.id,'setCondition')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowChat.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bx-vector font-13"></i>&nbsp;Multi Condition</div>
                    <div class="box">
                        <div class="button-contents">
                            <div id="multiconditionChild">
                                <div class="button-btn-text" id="multiconditioncode1">Default</div>
                            </div>
                            <div class="button-btn-text false" id="conditioncodendfalse">False</div>
                        </div>
                    </div>
                </div>
                `
                editor.addNode('setMultiCondition', input, 2, pos_x, pos_y, 'setMultiCondition', {}, setMultiCondition);
                break;
            case 'setQuestion':
                var id = flowChat.getUniqueId();
                var setQuestion = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowChat.showQuestionForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
					<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowChat.copyNode(this.id,'setQuestion')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowChat.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bx-file font-13"></i>&nbsp;Question</div>
                    <div class="box"><div class="button-contents"><div class="question-text"></div></div></div>
                </div>
                `
                editor.addNode('setQuestion', input, output, pos_x, pos_y, 'setQuestion', {}, setQuestion);
                break;

            case 'setLiveChat':
                var id = flowChat.getUniqueId();
                var setLiveChat = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowChat.showLiveChatForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
                    <a href="javascript:void(0)" id="copy`+ id + `" onclick="flowChat.copyNode(this.id,'setLiveChat')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowChat.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bx-user font-13"></i>&nbsp;Live agent</div>
                    <div class="box">
                        <div class="button-contents">
                            <div class="livechat-text"></div>

                        </div>
                    </div>
                </div>
                `
                editor.addNode('setLiveChat', input, 0, pos_x, pos_y, 'setLiveChat', {}, setLiveChat);
                break;
            case 'setWhatsappPayment':
                var id = flowChat.getUniqueId();
                var setWhatsappPayment = `
                <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                    <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowChat.showsetWhatsappPaymentForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                    <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
                    <a href="javascript:void(0)" id="copy`+ id + `" onclick="flowChat.copyNode(this.id,'setWhatsappPayment')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                    <a href="javascript:void(0)" id="set`+ id + `" onclick="flowChat.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
                </div>
                <div>
                    <div class="startnode" title="Start node">Start</div>
                    <div class="title-box"><i class="bx bxs-dollar-circle font-13"></i>&nbsp;WA Payment</div>
                    <div class="box">
                        <div class="button-contents">
                            <div class="whatsapppayment-text"></div>

                        </div>
                    </div>
                </div>
                `
                editor.addNode('setWhatsappPayment', input, 0, pos_x, pos_y, 'setLiveChat', {}, setWhatsappPayment);
                break;
            case 'setCatalogue':
                var id = flowChat.getUniqueId();
                var setCatalogue = `
            <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowChat.showCatalogForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
				<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowChat.copyNode(this.id,'setCatalogue')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                <a href="javascript:void(0)" id="set`+ id + `" onclick="flowChat.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
            </div>
            <div>
                <div class="startnode" title="Start node">Start</div>
                <div class="title-box"><i class="bx bxs-cart-add font-13"></i>&nbsp;Catalogue</div>
                <div class="box">
                    <div class="button-contents">
                        <div class="catalog-product-type-text"></div>
                        <div class="catalog-header-text"></div>
                        <div class="catalog-body-text"></div>
                        <div class="catalog-footer-text"></div>

                        <div class="catalog-section" id="section_1">
                            <div class="catalog-section-text"></div>
                            <div class="catalog-section-text"></div>
                            <div class="catalog-section-text"></div>
                            <div class="catalog-section-text"></div>
                            <div class="catalog-section-text"></div>
                        </div>
                    </div>
                </div>
            </div>
            `
                editor.addNode('setCatalogue', input, output, pos_x, pos_y, 'setWebhook', {}, setCatalogue);
                break;
            case 'setCataloguePayment':
                var id = flowChat.getUniqueId();
                var setCataloguePayment = `
            <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                <a href="javascript:void(0)" id="edit`+ id + `" onclick="flowChat.showCatalogPaymentForm(this.id)" class="btn"><i class="bx bxs-edit-alt me-0" title="Edit Node"></i></a>
                <a href="javascript:void(0)" id="delete`+ id + `" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="bx bxs-trash-alt me-0" title="Delete Node"></i></a>
				<a href="javascript:void(0)" id="copy`+ id + `" onclick="flowChat.copyNode(this.id,'setCataloguePayment')" class="btn"><i class="bx bxs-copy me-0" title="Copy Node"></i></a>
                <a href="javascript:void(0)" id="set`+ id + `" onclick="flowChat.setStartNode(this.id)" class="btn"><i class="bx bxs-flag-alt me-0" title="Set Start Node"></i></a>
            </div>
            <div>
                <div class="startnode" title="Start node">Start</div>
                <div class="title-box"><i class="bx bxs-dollar-circle font-13"></i>&nbsp;Catalogue Payment</div>
                <div class="box">
                    <div class="button-contents">
                        <div class="catalog-payment-type-text"></div>
                        <div class="catalog-payment-header-text"></div>
                        <div class="catalog-payment-body-text"></div>
                        <div class="catalog-payment-footer-text"></div>
                    </div>
                </div>
            </div>
            `
                editor.addNode('setCataloguePayment', input, 0, pos_x, pos_y, 'setWebhook', {}, setCataloguePayment);
                break;
            case 'sendWhatsappTemplate':
                var botId =getUrlVars()["id"].replace('#', '');
                var sendWhatsappTemplate = `
            <div id="dvSendWhatsappMessageBox_{{_nodeid_}}"><div class="title-box"><i class="bx bx-message-square-detail font-13"></i>&nbsp;Whatsapp Template
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'12')" class="btn"><i class="fa fa-edit me-0" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash me-0" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxItems_{{_nodeid_}}" class="box"></div>
                                    <div id="dvBoxWhatsappTemplateButton_{{_nodeid_}}" class="box"></div></div></div>
            `;
                var nodeId = editor.addNode('sendWhatsappTemplate', input, output, pos_x, pos_y, 'sendWhatsappTemplate', {}, sendWhatsappTemplate);
                this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=12&botId=" + botId, "", 'GET', true).done(function (bot) {
                    var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                    bsOffcanvas.show()
                    $('#offcanvasLabel').html("Send Flow Message");
                    $('#dvControlFlow').html(bot);
                    flowChat.Export();

                }).fail(function (error, status, log) {
                    if (error.status == 200) {

                    }
                });
                flowChat.applyEvent(nodeId);
                break;
            case 'sendAgentNotification':
                var botId =getUrlVars()["id"].replace('#', '');
                var sendAgentNotificationHtml = `<div id="dvsendAgentNotification_{{_nodeid_}}"><div class="title-box"><i class="bx bx-message-square-detail font-13"></i>&nbsp;Send Agent Notification
                             <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                 <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'9')" class="btn"><i class="fa fa-edit me-0" title="Edit Node"></i></a>
                                 <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash me-0" title="Delete Node"></i></a>
                             </div>
                         </div>
                         <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                         <div id="dvBoxsendAgentNotification_{{_nodeid_}}" class="boxNodeContent"></div>
                         <div id="dvBoxsendAgentNotificationButton_{{_nodeid_}}" class="box"></div></div>
                         </div>`;
                output = 0;
                var nodeId = editor.addNode('sendAgentNotification', input, output, pos_x, pos_y, 'nodeOutputButton', {}, sendAgentNotificationHtml);
                this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=9&botId=" + botId, "", 'GET', true).done(function (bot) {
                    var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                    bsOffcanvas.show()
                    $('#offcanvasLabel').html("Send Agent Notification");
                    $('#dvControlFlow').html(bot);
                    flowChat.Export();
                }).fail(function (error, status, log) {

                });
                flowChat.applyEvent(nodeId);
                break;
            default:
        }
    },
    addNodeToDrawFlow: function (name, pos_x, pos_y, nodeHtml, input = 0, output = 1) {
       
        if (editor.editor_mode === 'fixed') {
            return false;
        }
        pos_x = pos_x * (editor.precanvas.clientWidth / (editor.precanvas.clientWidth * editor.zoom)) - (editor.precanvas.getBoundingClientRect().x * (editor.precanvas.clientWidth / (editor.precanvas.clientWidth * editor.zoom)));
        pos_y = pos_y * (editor.precanvas.clientHeight / (editor.precanvas.clientHeight * editor.zoom)) - (editor.precanvas.getBoundingClientRect().y * (editor.precanvas.clientHeight / (editor.precanvas.clientHeight * editor.zoom)));
        editor.addNode(name, input, output, pos_x, pos_y, name, {}, nodeHtml);
    },
    connectionStart: function () {

        editor.on('connectionStart', function (connections) {

            //console.log(connections);
            startConnectionJson = connections;
        })
    },
    showRightClickMenu: function () {
        /*editor.on("contextmenu",function(event){
            event.preventDefault();
            // Show contextmenu
            $(".node-selection-menu").finish().toggle(100).
            // In the right position (the mouse)
            css({
                top: event.pageY-110 + "px",
                left: event.pageX + "px"
            });
            //console.log("pageY: "+event.pageY,"pageX: "+event.pageX)
        })*/
        editor.on('connectionCancel', function (event) {
            if (event) {
                var e = window.event;
                $(".node-selection-menu").finish().toggle(100).
                    // In the right position (the mouse)
                    css({
                        top: (e.pageY - 150) + "px",
                        left:  (e.pageX - 50) + "px"
                    });
            }
        })
    },
    hideRightClickMenu: function () {
        // If the document is clicked somewhere
        $(document).bind("mousedown", function (e) {
            // If the clicked element is not the menu
            if (!$(e.target).parents(".node-selection-menu").length > 0) {
                // Hide it
                $(".node-selection-menu").hide(100);
            }
        });
    },
    ifRightMenuClick: function () {
        // If the menu element is clicked
        $(".node-selection-menu li").click(function (event) {
            // This is the triggered action name
            //console.log("pageY: "+event.pageY,"pageX: "+event.pageX)
            switch ($(this).attr("data-action")) {
                // A case for each action. Your actions here
                case "sendAMessage": flowChat.onFlowAddEdit('sendAMessage', event.pageX, event.pageY, true); break;
                case "sendFlowMessage": flowChat.onFlowAddEdit('sendFlowMessage', event.pageX, event.pageY, true); break;
                case "askQuestionButton": flowChat.onFlowAddEdit('askQuestionButton', event.pageX, event.pageY, true); break;
                case "askQuestionList": flowChat.addNodeToDrawFlow('askQuestionList', event.pageX, event.pageY, true); break;
                case "setCondition": flowChat.addNodeToDrawFlow('setCondition', event.pageX, event.pageY, true); break;
                case "setMultiCondition": flowChat.addNodeToDrawFlow('setMultiCondition', event.pageX, event.pageY, true); break;
                case "setQuestion": flowChat.addNodeToDrawFlow('setQuestion', event.pageX, event.pageY, true); break;
                case "ctaButton": flowChat.onFlowAddEdit('ctaButton', event.pageX, event.pageY, true); break;
                case "setWebhook": flowChat.onFlowAddEdit('setWebhook', event.pageX, event.pageY, true); break;
                case "setMultiList": flowChat.onFlowAddEdit('setMultiList', event.pageX, event.pageY, true); break;
                case "exportToGoogleSheet": flowChat.onFlowAddEdit('exportToGoogleSheet', event.pageX, event.pageY, true); break;
                case "setLiveChat": flowChat.addNodeToDrawFlow('setLiveChat', event.pageX, event.pageY, true); break;
                case "setWhatsappPayment": flowChat.addNodeToDrawFlow('setWhatsappPayment', event.pageX, event.pageY, true); break;
                case "setCatalogue": flowChat.addNodeToDrawFlow('setCatalogue', event.pageX, event.pageY, true); break;
                case "setCataloguePayment": flowChat.addNodeToDrawFlow('setCataloguePayment', event.pageX, event.pageY, true); break;
                case "sendWhatsappTemplate": flowChat.onFlowAddEdit('sendWhatsappTemplate', event.pageX, event.pageY, true); break;
                case "askQuestionMessage": flowChat.onFlowAddEdit('askQuestionMessage', event.pageX, event.pageY, true); break;
                case "sendAgentNotification": flowChat.onFlowAddEdit('sendAgentNotification', event.pageX, event.pageY, true); break;
            }
            // Hide it AFTER the action was triggered
            $(".node-selection-menu").hide(100);
        });

        // ✅ For horizontal node selection menu
        $(".node-selection-menu-horizontal li").on("click", function (event) {
            debugger;
            const action = $(this).data("action");

            switch (action) {
                case "sendAMessage": flowChat.onFlowAddEdit('sendAMessage', event.pageX, event.pageY, true); break;
                case "sendFlowMessage": flowChat.onFlowAddEdit('sendFlowMessage', event.pageX, event.pageY, true); break;
                case "askQuestionButton": flowChat.onFlowAddEdit('askQuestionButton', event.pageX, event.pageY, true); break;
                case "askQuestionList": flowChat.addNodeToDrawFlow('askQuestionList', event.pageX, event.pageY, true); break;
                case "setCondition": flowChat.addNodeToDrawFlow('setCondition', event.pageX, event.pageY, true); break;
                case "setMultiCondition": flowChat.addNodeToDrawFlow('setMultiCondition', event.pageX, event.pageY, true); break;
                case "setQuestion": flowChat.addNodeToDrawFlow('setQuestion', event.pageX, event.pageY, true); break;
                case "ctaButton": flowChat.onFlowAddEdit('ctaButton', event.pageX, event.pageY, true); break;
                case "setWebhook": flowChat.onFlowAddEdit('setWebhook', event.pageX, event.pageY, true); break;
                case "setMultiList": flowChat.onFlowAddEdit('setMultiList', event.pageX, event.pageY, true); break;
                case "exportToGoogleSheet": flowChat.onFlowAddEdit('exportToGoogleSheet', event.pageX, event.pageY, true); break;
                case "setLiveChat": flowChat.addNodeToDrawFlow('setLiveChat', event.pageX, event.pageY, true); break;
                case "setWhatsappPayment": flowChat.addNodeToDrawFlow('setWhatsappPayment', event.pageX, event.pageY, true); break;
                case "setCatalogue": flowChat.addNodeToDrawFlow('setCatalogue', event.pageX, event.pageY, true); break;
                case "setCataloguePayment": flowChat.addNodeToDrawFlow('setCataloguePayment', event.pageX, event.pageY, true); break;
                case "sendWhatsappTemplate": flowChat.onFlowAddEdit('sendWhatsappTemplate', event.pageX, event.pageY, true); break;
                case "askQuestionMessage": flowChat.onFlowAddEdit('askQuestionMessage', event.pageX, event.pageY, true); break;
                case "sendAgentNotification": flowChat.onFlowAddEdit('sendAgentNotification', event.pageX, event.pageY, true); break;
            }

          
        });
        $(document).on("contextmenu", ".Welcome_trigger ", function (event) {
            event.preventDefault();

            // Position the menu near the cursor
            $(".node-selection-menu-horizontal").css({
                top: (event.pageY - 10) + 'px',
                left: (event.pageX - 10) + 'px'
            }).show();
        });

    },

    //FORM FUNCTIONALITY
    //SEND MESSAGE
    showSendAMessageForm: function (id) {

        //formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var botId =getUrlVars()["id"].replace('#', '');
        $.get("WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeid=" + requestNodeId + "&flowType=1&botId=" + botId, function (data) {
            $("#drawflow-right-panel").html(data);
            if (bot != null && bot != undefined) {
                welcomeTriggerKeyword = "No trigger message configured please configure any.";
                if (flowChat.isNotEmptyOrNull(bot.TriggerKeywords)) {
                    var welcomeTriggerKeyword = "On Message contains like : " + bot.TriggerKeywords.replaceAll("|", ", ");
                }
                var welcomeNodeHtml = flowChat.getWelcomeNode(welcomeTriggerKeyword);
                flowChat.addNodeToDrawFlow("Welcome_trigger", 140, 220, welcomeNodeHtml, 0);
            }
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //Flow Message
    showFlowMessageForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-multi-condition-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //AskQuestionMessage
    showAskSendAMessageForm: function (id) {
        //formApp.cancelAddEditForm();
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-multi-condition-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //ASK QUESTION BUTTON
    showButtonForm: function (id) {

        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-question-button-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //LIST
    showListForm: function (id) {

        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-question-list-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //SET CONDITION

    showConditionForm: function (id) {

        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-condition-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //Multi condition form
    showMultiConditionForm: function (id) {

        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-multi-condition-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //Question
    showQuestionForm: function (id) {
        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-question-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //WEBHOOK
    showWebhookForm: function (id) {

        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-webhook-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //LIVE CHAT FORM
    showLiveChatForm: function (id) {

        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-live-chat-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //WhatsappPayment
    showsetWhatsappPaymentForm: function (id) {

        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-whatsapp-payment-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //CATALOG FORM
    showCatalogForm: function (id) {

        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-catalog-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    showCatalogPaymentForm: function (id) {

        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-flow-builder-catalog-payment-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    showsendWhatsappTemplateForm: function (id) {

        formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        $.get("/show-whatsapp-template-form?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    },
    //editNode: function (id, flowType) {
    //    debugger;
    //    var node = document.getElementById("node-" + id);
    //    var botId =getUrlVars()["id"].replace('#', '');
    //    id = id.replace("edit_", "");
    //    $.get("/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView",
    //        { nodeId: id, flowType: flowType, botId: botId },
          
    //    ).done(function (bot) {           
    //        var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
    //        bsOffcanvas.show()
         
    //        $('#offcanvasLabel').html("Edit Node");
    //        $('#dvControlFlow').html(bot);
           
    //        flowChat.Export();
          
    //    }).fail(function (error, status, log) {
    //        if (error.status == 200) {
                
    //        }
    //    });

        
    //},
    editNode: function (id, flowType) {
        debugger;
        var botId = getUrlVars()["id"].replace('#', '');
        id = id.replace("edit_", "");
        console.log("Edit click par bhejne wala ID:", id);
        $.get("/WAMessage/WAChatBotFlowBuilder/GetBotFlowPartialView?nodeId=" + id + "&flowType=" + flowType + "&botId=" + botId,
            function (bot) {
                var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction);
                bsOffcanvas.show();
                $('#offcanvasLabel').html("Edit Node");
                $('#dvControlFlow').html(bot);
                console.log(bot);
                flowChat.Export();
            }
        ).fail(function (error) {
            console.log("Error loading partial view:", error);
        });
    },


    deleteNode: function (id) {
        debugger;
        //Swal.fire({ title: 'Send A Message', html: "ARe you sure!" });
        //var form = event.target.form; // storing the form
        Swal.fire({
            title: 'Are you sure?',
            text: "You want to delete this node? Make sure all sub nodes with this node will be removed. Once deleted, you will not be able to recover this nodes!",
            type: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#3085d6',
            cancelButtonColor: '#d33',
            confirmButtonText: 'Yes, delete it!'
        }).then((result) => {
            if (result.isConfirmed) {
                debugger;
                id = id.replace('delete_', '');
                var botId =getUrlVars()["id"].replace('#', '');
                id = id.replace("edit_", "");
               
                this.ajaxCall('/WAMessage/WAChatBotFlowBuilder/DeleteNodeFlow?nodeId=' + id + "&botId=" + botId, "", 'GET', true)
                    .done(function (data) {                   
                        debugger;
                        var status = data.message.split(':')[0];
                        var nodeList = data.message.split(':')[1].split(',');
                    if (status) {
                        
                        try {
                            editor.removeNodeId("node-" + id);
                        } catch (e) {
                        }   
                        
                        flowChat.Export();
                        flowChat.UpdateFlowData();
                        Swal.fire({ title: 'Bot Node Delete Request', html: "Node(s) deleted successfully!" });
                    }
                    else {
                        Swal.fire({ title: 'Bot Node Delete Request', html: data.Message });
                    }
                }).fail(function (error, status, log) {
                   
                    console.log(error);
                    console.log(log);
                });
            }
        });

    },
    setStartNode: function (id) {

        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        var removeFlagParentId = "";
        getConfirmation("Do you want to set this node as start node?", function () {
            $.get("/set-start-node?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
                if (data.trim() == true) {
                    $(".drawflow-node .startnode").each(function () {
                        if ($(this).hasClass("active")) {
                            removeFlagParentId = $(this).parent().parent().parent().attr('id');
                            $(this).removeClass("active");
                        }
                    })
                    $("#" + requestNodeId + " .startnode").addClass("active");
                    var nodes = requestNodeId.split("-");
                    var nodeid = nodes[1];
                    var html = $("#" + requestNodeId + " .drawflow_content_node").html();
                    //removeFlag
                    if (removeFlagParentId != '') {
                        var nodes2 = removeFlagParentId.split("-");
                        var nodeid2 = nodes2[1];
                        var html2 = $("#" + removeFlagParentId + " .drawflow_content_node").html();
                        editor.drawflow.drawflow.Home.data[nodeid2].html = html2;
                    }
                    editor.drawflow.drawflow.Home.data[nodeid].html = html;
                    flowChat.Export();
                }
                else {
                    getErrorMessage("Before making this node as start node please save it through the edit button");
                }
            })
        })
    },
    copyNode: function (id, type) {

        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var flowId = $("#_hflowid").val();
        var leftPos = $("#" + requestNodeId).css('left');
        var topPos = $("#" + requestNodeId).css('top');
        startConnectionJson = "";
        getConfirmation("Do you want to copy this node?", function () {
            flowChat.addNodeToDrawFlow(type, leftPos, topPos, true);
            setTimeout(() => {
                $.get("/copy-node?nodeid=" + requestNodeId + "&flowid=" + flowId + "&newNodeId=" + gNodeId, function (data) {
                    if (data.trim() == true) {
                        var counter = 0;
                        $("#" + requestNodeId + " .output").each(function (counter) {
                            counter++;
                            if (counter > 1) {
                                if (type != 'setCondition') {
                                    editor.addNodeOutput(gNodeId);
                                }
                            }
                        });
                        var html = "<div>" + $("#" + requestNodeId + " .drawflow_content_node div:eq(1)").html() + "</div>";
                        var newHtml = '<div class="btn-group shortMenu" role="group" aria-label="Basic example" style="display: none;">' + $("#node-" + gNodeId + " .drawflow_content_node div:eq(0)").html() + '</div>';
                        var filterHtml = newHtml + html;
                        var pattern = new RegExp(requestNodeId + "_", "g");
                        filterHtml = filterHtml.replace(pattern, "node-" + gNodeId + "_");
                        filterHtml = filterHtml.replace('startnode active', 'startnode');
                        editor.drawflow.drawflow.Home.data[gNodeId].html = filterHtml;
                        $("#node-" + gNodeId + " .drawflow_content_node").html(filterHtml);
                        $("#node-" + gNodeId + " .title-box .nodeidclass").remove();
                        gNodeId = 0;
                        flowChat.Export();
                    }
                })
            }, 1000);

        })
    },
    getConfirmation: function (msg) {

        return confirm(msg);
    },
    addNodeOutput: function () {
        console.log("handling node :" + gNodeId);
        editor.addNodeOutput(gNodeId);
        //editor.updateConnectionNodes("node-"+gNodeId);
    },
    updateNodeDataById: function (nodeId) {

    },
    updateNodeHtmlById: function (nodeId) {

        //editor.drawflow.drawflow.Home.data[globalNodeId].html
        //editor.addNodeOutput(nodeId)
        //editor.addNodeInput(id)
    },
    updateOutputNodeByIdForMessage: function (nodeId, counter, type) {

        console.log(nodeId);
        switch (type) {
            case "Message":
                var html = `<div class="message_text" id="message-text` + counter + `"></div>`;
                $("#" + nodeId + " .box").append(html);
                break;
            case "Image":
                var html = `<div class="image-content" id="image_content` + counter + `"><div class="image-preview"><img src="/assets/images/icons/media-sample.jpg" height="90px"></div><div class="imessage_text" id="imessage-text` + counter + `"></div></div>`;
                $("#" + nodeId + " .box").append(html);
                break;
            case "Document":
                var html = `<div class="document-content" id="document_content` + counter + `"><div class="document-preview"><img src="/assets/images/icons/Pdf.png" height="150px"></div></div>`;
                $("#" + nodeId + " .box").append(html);
                break;
        }
    },
    removeOutputNodeByIdForMessage: function (nodeId, mId, type) {

        console.log("removeOutputNodeByIdForMessage-" + mId);
        switch (type) {
            case "Message":
                $("#" + nodeId + " #message-text" + mId).remove();
                break;
            case "Image":
                $("#" + nodeId + " #image_content" + mId).remove();
                break;
            case "Document":
                $("#" + nodeId + " #document_content" + mId).remove();
                break;
        }

    },
    updateOutputNodeByIdForQuestion: function (nodeId, counter) {
       
        console.log("removeOutputNodeByIdForMessage-" + nodeId);
        var nodes = nodeId.split("-");
        var nodeid = parseInt(nodes[1]);
        var theValue = $("#variant0").val();
        var _counter = $("#_counter").val();
        if (theValue != '') {
            var html = `<div class="button-btn-text" id="variantnd` + counter + `">` + theValue + `</div>`;
            $("#" + nodeId + " .button-contents").append(html);
            if (counter > 1) {
                if ($("#" + nodeId + " .output").length < _counter) {
                    editor.addNodeOutput(nodeid);
                }
            }
            $("#variant0").val("");
        }
    },
    removeOutputNodeByIdForQuestion: function (nodeId, counter) {
        console.log("removeOutputNodeByIdForQuestion-" + nodeId);
        //console.log(nodeId);
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        var _counter = $("#_counter").val();
        $("#" + nodeId + " #variantnd" + counter).remove();
        if (_counter > 0) {
            if ($("#" + nodeId + " .output").length > _counter) {
                editor.removeNodeOutput(nodeid, "output_" + _counter);
            }
        }
    },
    updateOutputNodeByIdForButton: function (nodeId, counter) {
        console.log("updateOutputNodeByIdForButton-" + nodeId);
        var nodes = nodeId.split("-");
        var nodeid = parseInt(nodes[1]);
        var subcounter = counter - 1;
        $("#" + nodeId + " .button-btn-text:eq(" + subcounter + ")").removeClass("item-hide");
        $("#button_text" + counter).trigger("keyup");
        //console.log(nodeid);
        if ($("#" + nodeId + " .output").length < counter) {
            editor.addNodeOutput(nodeid);
        }
    },
    removeOutputNodeByIdForButton: function (nodeId, counter) {
        console.log("removeOutputNodeByIdForButton-" + nodeId);
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        var subcounter = counter + 1;
        $("#" + nodeId + " .button-btn-text:eq(" + counter + ")").empty().addClass("item-hide");
        if ($("#" + nodeId + " .output").length > counter) {
            editor.removeNodeOutput(nodeid, "output_" + subcounter);
        }
    },
    updateOutputNodeByIdForWebhook: function (nodeId, counter) {
        console.log("updateOutputNodeByIdForWebhook-" + nodeId);

        var nodes = nodeId.split("-");
        var nodeid = parseInt(nodes[1]);
        var theValue = $("#responsecode0").val();
        if (theValue != '') {
            var html = `<div class="button-btn-text" id="responsecodend` + counter + `">` + theValue + `</div>`;
            $("#" + nodeId + " .button-contents").append(html);
            if (counter > 1) {
                if ($("#" + nodeId + " .output").length < counter) {
                    editor.addNodeOutput(nodeid);
                }
            }
            $("#responsecode0").val("");
        }
    },
    removeOutputNodeByIdForWebhook: function (nodeId, counter) {
        console.log("removeOutputNodeByIdForWebhook-" + nodeId);

        //console.log(nodeId);
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        var _counter = $("#_counter").val();
        $("#" + nodeId + " #responsecodend" + counter).remove();
        if (_counter > 0) {
            if ($("#" + nodeId + " .output").length > _counter) {
                editor.removeNodeOutput(nodeid, "output_" + _counter);
            }
        }
    },
    updateOutputNodeByIdForMultiCondition: function (nodeId, counter) {

        var nodes = nodeId.split("-");
        var nodeid = parseInt(nodes[1]);
        var theValue = $("#compaire_text" + counter).val();
        if (theValue != '') {
            var html = `<div class="button-btn-text" id="multiconditioncode` + counter + `">` + theValue + `</div>`;
            $("#" + nodeId + " .button-contents #multiconditionChild").append(html);
            if (counter > 1) {
                //if($("#"+nodeId+" .output").length < counter){}
                editor.addNodeOutput(nodeid);
            }
        }
    },
    removeOutputNodeByIdForMultiCondition: function (nodeId, counter) {
        console.log("removeOutputNodeByIdForMultiCondition-" + nodeId);

        //console.log(nodeId);
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        var _counter = $("#_counter").val();
        $("#" + nodeId + " #multiconditioncode" + counter).remove();
        if (_counter > 0) {
            //if($("#"+nodeId+" .output").length > _counter){}
            editor.removeNodeOutput(nodeid, "output_" + _counter);
        }
    },
    updateOutputNodeByIdForList: function (nodeId, sectionid, rowid, type) {
        console.log("updateOutputNodeByIdForList-" + nodeId);

        var section_id = sectionid - 1;
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        //console.log("rowid:"+rowid+"nodeId"+nodeId+" sectionid: "+sectionid);
        var _rowcounter = $("#_rowcounter").val();
        if (type == undefined) {
            var html = `<div class="list-row" id="` + nodeId + `_` + rowid + `"><div class="list-btn-text">Default row</div><div class="list-description-text" id="desc` + rowid + `"></div></div>`;
            $("#" + nodeId + " .list-section:eq(" + section_id + ")").append(html);
            $("#row_text" + rowid).trigger("keyup");
            if ($("#" + nodeId + " .output").length < _rowcounter) {
                editor.addNodeOutput(nodeid);
            }
        }
        else {
            var html = `<div class="list-section" id="section_` + sectionid + `"><div class="list-section-text">Section</div><div class="list-row" id="` + nodeId + `_` + rowid + `"><div class="list-btn-text">Default row</div><div class="list-description-text" id="desc` + rowid + `"></div></div></div>`;
            $("#" + nodeId + " .button-contents").append(html);
            $("#row_text" + rowid).trigger("keyup");
            if ($("#" + nodeId + " .output").length < _rowcounter) {
                editor.addNodeOutput(nodeid);
            }
        }
    },
    removeOutputNodeByIdForList: function (nodeId, rowid) {
        console.log("removeOutputNodeByIdForList-" + nodeId);

        var row_id = rowid - 1;
        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        var parentId = $("#" + nodeId + "_" + rowid).parent().attr("id");
        var parentids = parentId.split("_");
        parentid = parentids[1];
        var elementLength = $("#" + nodeId + " #" + parentId + " .list-row").length;
        var lastnodeoutputNumber = $("#" + nodeId + " .outputs .output").length;
        //console.log("nodeid:"+nodeId+" sectionid:"+parentId+"rowsid:"+rowid+"outputnode:"+lastnodeoutputNumber);
        var _rowcounter = $("#_counter").val();
        if (elementLength == 1) {
            $("#" + nodeId + " #" + parentId).remove();//section
        } else {
            $("#" + nodeId + "_" + rowid).remove();//row
        }
        if ($("#" + nodeId + " .output").length > _rowcounter) {
            editor.removeNodeOutput(nodeid, "output_" + lastnodeoutputNumber);
        }
    },
    removeOutputNodeByIdForSectionList: function (nodeId, sectionId) {
        console.log("removeOutputNodeByIdForSectionList-" + nodeId);

        var nodes = nodeId.split("-");
        var nodeid = nodes[1];
        $("#" + nodeId + " #section_" + sectionId + " .list-row").each(function () {
            lastnodeoutputNumber = $("#" + nodeId + " .outputs .output").length;
            $(this).remove();
            editor.removeNodeOutput(nodeid, "output_" + lastnodeoutputNumber);
            //console.log("output_"+lastnodeoutputNumber);
        });
        $("#" + nodeId + " #section_" + sectionId).remove();
    },
    resetNode: function (nodeid, type) {
        console.log("resetNode-" + nodeId);

        var nodes = nodeid.split("-");
        var node_id = nodes[1];
        $("#" + nodeid + " .title-box .nodetitle").remove();
        switch (type) {
            case "Button":
                $("#" + nodeid + " .button-header-text").empty();
                $("#" + nodeid + " .button-body-text").html('Ask a question here');
                $("#" + nodeid + " .button-footer-text").empty();
                $("#" + nodeid + " .button-btn-text:eq(0)").html('Answer 1');
                //console.log(node_id);
                if ($("#" + nodeid + " .button-btn-text:eq(1)").hasClass('item-hide') == false) {
                    editor.removeNodeOutput(node_id, "output_2");
                    $("#" + nodeid + " .button-btn-text:eq(1)").empty().addClass('item-hide');
                }
                if ($("#" + nodeid + " .button-btn-text:eq(2)").hasClass('item-hide') == false) {
                    editor.removeNodeOutput(node_id, "output_2");
                    $("#" + nodeid + " .button-btn-text:eq(2)").empty().addClass('item-hide');
                }
                break;
            case "List":
                $("#" + nodeid + " .list-section:gt(0)").remove();
                $("#" + nodeid + " #section_1 .list-row:gt(0)").remove();
                $("#" + nodeid + " #section_1 .list-body-text").html('Ask a question here');
                $("#" + nodeid + " .list-btn-menu").html('Menu here');
                $("#" + nodeid + " #section_1 .list-section-text").html('Section');
                $("#" + nodeid + " #section_1 .list-footer-text").empty();
                $("#" + nodeid + " #section_1 .list-header-text").empty();
                //console.log(node_id);
                $("#" + nodeid + " .outputs .output:gt(0)").each(function () {
                    lastnodeoutputNumber = $("#" + nodeid + " .outputs .output").length;
                    editor.removeNodeOutput(node_id, "output_" + lastnodeoutputNumber);
                });
                break;
            case "Message":
                $("#" + nodeid + " .box").empty();
                break;
            case "Question":
                $("#" + nodeid + " .question-text").empty();
                $("#" + nodeid + " .button-btn-text").remove();
                $("#" + nodeid + " .outputs .output:gt(0)").each(function () {
                    lastnodeoutputNumber = $("#" + nodeid + " .outputs .output").length;
                    editor.removeNodeOutput(node_id, "output_" + lastnodeoutputNumber);
                });
                break;
            case "Webhook":
                $("#" + nodeid + " .webhook-text").empty();
                $("#" + nodeid + " .button-btn-text").remove();
                $("#" + nodeid + " .outputs .output:gt(0)").each(function () {
                    lastnodeoutputNumber = $("#drawflow #" + nodeid + " .outputs .output").length;
                    editor.removeNodeOutput(node_id, "output_" + lastnodeoutputNumber);
                });
                break;

            case "Catalogue":
                $("#" + nodeid + " .catalog-product-type-text").empty();
                $("#" + nodeid + " .catalog-header-text").empty();
                $("#" + nodeid + " .catalog-body-text").empty();
                $("#" + nodeid + " .catalog-footer-text").empty();
                $("#" + nodeid + " .catalog-section-text").empty();

                break;
            case "CataloguePayment":
                $("#" + nodeid + " .catalog-payment-type-text").empty();
                $("#" + nodeid + " .catalog-payment-header-text").empty();
                $("#" + nodeid + " .catalog-payment-body-text").empty();
                $("#" + nodeid + " .catalog-payment-footer-text").empty();

                break;
        }
    },
    Export: function () {
        var jsondata = JSON.stringify(editor.export());
        //console.log(jsondata);
        $("#_flowdata").val(jsondata);
        $("#flowBuilderForm").submit();
        if ($(".switcher-wrapper").hasClass("switcher-toggled") == true) {
            $(".switcher-wrapper").toggleClass("switcher-toggled");
            $("#drawflow-right-panel").html('');
        }
    },
    UpdateFlowData: function () {
       
        var botId =getUrlVars()["id"].replace('#', '');
        var jsondata = JSON.stringify(editor.export());
        $("#_flowdata").val(jsondata);
        var formData = new FormData();
        formData.append("_flowdata", jsondata);
        formData.append("botid", botId);
        $.ajax({
            url: '/WAMessage/WAChatBotFlowBuilder/UpdateFlowData',
            type: "POST",
            data: formData,
            processData: false,
            contentType: false,
            success: function (data) {
               
                var btnCloseOffCanvas = document.getElementById('btnCloseOffCanvas');
                btnCloseOffCanvas.click();
                btnCloseOffCanvas.click();
            },
            failure: function (response) {
               
                // alert(response.responseText);
            },
            error: function (xhr, ajaxOptions, thrownError) {
               
                //alert(xhr.status);
            }
        });
    },
    TestBot: function () {

        var botId =getUrlVars()["id"].replace('#', '');
        $.get("/WAMessage/WAChatBotFlowBuilder/TestChatbot?botId=" + botId, function (data) {
            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
            bsOffcanvas.show()
            $('#offcanvasLabel').html("Bot Simulator");
            $('#dvControlFlow').html(data);
            //$("#drawflow-right-panel").html(data);
            //if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
            //    $(".switcher-wrapper").toggleClass("switcher-toggled");
            //}
        })
    },
    fullscreen: function () {

        console.log($(window).height());
        $(".email-wrapper").css({
            'z-index': 99,
            position: 'fixed',
            width: ($(window).width() + 20) + 'px',
            height: $(window).height() + "px",
            top: 0,
            left: 0,
        });
    },
    Exitfullscreen: function () {

        $(".email-wrapper").css({
            'z-index': 16,
            position: '',
            width: '99%',
            height: '78vh',
            top: 0,
            left: 0
        });
    },
    showConnectionReport: function () {

        var flowId = $("#_hflowid").val();
        $.get("/show-connection-report?flowid=" + flowId, function (data) {
            $("#drawflow-right-panel").html(data);
            if ($(".switcher-wrapper").hasClass("switcher-toggled") == false) {
                $(".switcher-wrapper").toggleClass("switcher-toggled");
            }
        })
    }
}

flowChat.init();
//$('#multiple-select-custom-field').select2({
//    theme: "bootstrap-5",
//    width: $(this).data('width') ? $(this).data('width') : $(this).hasClass('w-100') ? '100%' : 'style',
//    placeholder: $(this).data('placeholder'),
//    closeOnSelect: false,
//    tags: true
//});


