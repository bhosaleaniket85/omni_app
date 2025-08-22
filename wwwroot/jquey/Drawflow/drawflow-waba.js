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
    //onNewEventClick: function () {
    //    //var botId = $("#botid").val();
    //    var botId = getUrlVars()["id"].replace('#', '');
    //    $('#dvControlFlow').html("<h3>Please wait...</h3>");
    //    $.ajax({
    //        type: "GET",
    //        url: "/Voice/FlowBuilder/GetTriggerEventAction?botId=" + botId,
    //        data: '',
    //        dataType: "html",
    //        success: function (response) {
    //            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
    //            bsOffcanvas.show()
    //            //offCanEventAction.show();
    //            $('#offcanvasLabel').html("Whatsapp Event Keyword");
    //            $('#dvControlFlow').html(response);
    //        },
    //        failure: function (response) {
    //            //alert(response.responseText);
    //        },
    //        error: function (xhr, ajaxOptions, thrownError) {
    //            //OpenDialogBox(id, PostBackData, RCSFlowId, parentId);
    //        }
    //    });
    //    //MicroModal.show('mdlNewEvent'); // [1]
    //    //MicroModal.close('modal-id'); // [2]
    //},
    onNewEventClick: function () {
        debugger;
        //var botId = $("#botid").val();
        var botId = getUrlVars()["id"].replace('#', '');
        var nodeId = $('#NodeId').val();
        $('#dvControlFlow').html("<h3>Please wait...</h3>");
        $.ajax({
            type: "POST",
            url: "/Voice/FlowBuilder/SaveTriggerEvent?botId=" + botId + "&nodeId=" + nodeId,
            data: '',
            dataType: "html",
            success: function (data) {
                debugger;
                //dvTriggerFlowAction
                if (data != null && data != "") {
                    Swal.fire({ title: 'Flow Initiated', html: "" })
                    debugger;
                    var dvTriggerFlowAction = document.getElementById('btnNewEvent');
                    var welcomeTriggerKeyword = "Flow is Initiated";
                    dvTriggerFlowAction.innerHTML = welcomeTriggerKeyword;

                    // _nodeId = document.getElementsByClassName("drawflow-node Welcome_trigger")[0].id;
                    editor.drawflow.drawflow.Home.data[nodeId].html =
                        '<div id="dvWelcomeMessageBox">' + document.getElementById('dvWelcomeMessageBox').innerHTML + '</div>';
                    flowChat.UpdateFlowData();
                } else {
                    alert(data.Message);
                } 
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
    ajaxCall: function (url, data, type, async = false) {
        return $.ajax({
            url: url,
            type: type ? type : 'GET',
            data: data,
            async: async,
            contentType: 'application/json'
        });
    },
    loadBotFlow: function () {
        debugger;
        var botId = getUrlVars()["id"].replace('#', '');
        //var obj = { botId: botId };
        this.ajaxCall('/Voice/FlowBuilder/GetChatBotFlow?botId=' + botId, 'POST').done(function (data) {
            debugger;
            if (data != null && data != undefined) {
                welcomeTriggerKeyword = "<img src='/images/startup.gif' class='center'/>";
                if (flowChat.isNotEmptyOrNull(data.TriggerKeywords)) {
                    var welcomeTriggerKeyword = "On Message contains like : " + data.TriggerKeywords.replaceAll("|", ", ");
                }
                var welcomeNodeHtml = flowChat.getWelcomeNode(welcomeTriggerKeyword);
                flowChat.addNodeToDrawFlow("Welcome_trigger", 400, 300, welcomeNodeHtml, 0);
            }
        }).fail(function (error, status, log) {
            if (error.status == 200) {
                welcomeTriggerKeyword = "No trigger message configured please configure any.";
                var welcomeNodeHtml = flowChat.getWelcomeNode(welcomeTriggerKeyword);
                flowChat.addNodeToDrawFlow("Welcome_trigger", 400, 300, welcomeNodeHtml, 0);
            }
        });
    },
    getWelcomeNode: function (triggerMessage) {
        return '<div id="dvWelcomeMessageBox"><input id="NodeId" name="NodeId" type="hidden" value="{{_nodeid_}}"><div class="title-box" style="background-color: #e3195a;color: white;"><img src="/images/startupicon.png"/><span> <Strong>START</Strong></span></div><div class="box"><div class="message"> <p id=""> <div id="dvTriggerFlowAction" class="myCustomDiv">' + triggerMessage + '</div> </p></div><div class="button-contents"><div class="d-grid mx-auto"> <button class="btn btn-outline-primary pe-none" id="btnNewEvent" type="button" onclick="flowChat.onNewEventClick()"><span class="spinner-grow spinner-grow-sm me-2 fs-xs" role="status" aria-hidden="true"></span>This is an event that Initiate your bot</button></div></div></div></div>';
    },
    isNotEmptyOrNull: function (value) {
        if (value) {
            return true;
        }
        return false;
    },
    nodeCreated: function () {
        debugger;
        editor.on('nodeCreated', function (id) {
            debugger;
            //alert("Node created " + id);
            //create new entry in db for new node first
            gNodeId = id;
            var nodeId = id;
            var parentNodeId = startConnectionJson.output_id;
            var connection = editor.getNodeFromId(id);
            var name = connection.name;
            var botType = 0;
            switch (name) {
                case 'AudioFile':
                    botType = 1;
                    break;
                case 'AgentTransfer':
                    botType = 2;
                    break;
                case 'AudioFileWithGatherDTMF':
                    botType = 3;
                    break;
                case 'AudioFileWithDynamicDTMF':
                    botType = 4;
                    break;
                case 'Webhook':
                    botType = 5;
                    break;
                case 'TimeValidation':
                    botType = 6;
                    break;
                case 'AutoReply':
                    botType = 7;
                    break;
                case 'MissedCall':
                    botType = 8;
                    break;
                case 'VoiceRecording':
                    botType = 9;
                    break;
            }

            //var fromNodeId = startConnectionJson.output_id;
            //var toNodeId = id;
            //var fromOptionId = startConnectionJson.output_class;
            //var toOptionId = "input_1";

            var requestNodeId = $('#parentId_' + id).val(startConnectionJson.output_id);
            var botId = getUrlVars()["id"].replace('#', '');
            $.ajaxSetup({ async: false });
            $.get("/Voice/FlowBuilder/CreateConnectionNode?botId=" + parseInt(botId) + "&nodeId=" + nodeId + "&parentNodeId=" + parentNodeId + "&flowType=" + parseInt(botType), function (data) {
                debugger;
                if (data.status) {
                    if (startConnectionJson != '') {
                        if ($("#node-" + id + " .input_1").html() != undefined) {
                            editor.addConnection(startConnectionJson.output_id, id, startConnectionJson.output_class, 'input_1');
                            // editor.updateConnectionNodes(`node-${id}`);
                        }
                        else {
                            startConnectionJson = "";
                        }
                    }
                }
                else {
                    Swal.fire({ title: 'Bot Node Request', html: data.message });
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
        debugger;
        editor.on('connectionCreated', function (connection) {
            //console.log('Connection created');
            //console.log(connection.input_id);
            debugger;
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

            var botId = getUrlVars()["id"].replace('#', '');
            if (fromNodeId != '' && toNodeId != '' && fromOptionId != '' && toOptionId != '') {
                $.ajaxSetup({ async: false });
                $.get("/Voice/FlowBuilder/CreateConnection?botId=" + botId + "&fromNodeId=" + fromNodeId + "&toNodeId=" + toNodeId + "&fromOptionId=" + fromOptionId + "&toOptionId=" + toOptionId, function (data) {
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
        debugger;
        if (editor.editor_mode === 'fixed') {
            return false;
        }
        var parentNodeId = startConnectionJson.output_id;;
        var botId = getUrlVars()["id"].replace('#', '');
        pos_x = pos_x * (editor.precanvas.clientWidth / (editor.precanvas.clientWidth * editor.zoom)) - (editor.precanvas.getBoundingClientRect().x * (editor.precanvas.clientWidth / (editor.precanvas.clientWidth * editor.zoom)));
        pos_y = pos_y * (editor.precanvas.clientHeight / (editor.precanvas.clientHeight * editor.zoom)) - (editor.precanvas.getBoundingClientRect().y * (editor.precanvas.clientHeight / (editor.precanvas.clientHeight * editor.zoom)));
        //set t=1 for outputnode and n=1 for inputnode
        $.get("CheckIsValidChildNode?nodeId=" + parentNodeId + "&botId=" + botId + "&flowType=" + flowAction, function (data) {
            debugger;
            if (data.status) {
                switch (flowAction) {
                    case 'AudioFile':
                        var botId = getUrlVars()["id"].replace('#', '');
                        var audiofileHtml = `<div id="dvAudioFileBox_{{_nodeid_}}"><div class="title-box" style="background-color:#25d366;color: white;font-size: large;"><img src="/images/audiofile.png" />&nbsp;&nbsp; Play Audio File
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'1')" class="btn"> <i class="fa fa-edit" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash-can" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxItems_{{_nodeid_}}" class="box"></div></div>`;
                        var nodeId = editor.addNode('AudioFile', input, output, pos_x, pos_y, 'AudioFile', {}, audiofileHtml);
                        debugger;
                        $.get("GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=1&botId=" + botId, "", function (bot) {
                            // this.ajaxCall('/Voice/FlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=1&botId=" + botId, "", 'GET', true).done(function (bot) {
                            debugger;
                            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                            bsOffcanvas.show()
                            $('#offcanvasLabel').html("Node Settings");
                            $('#dvControlFlow').html(bot);
                            flowChat.Export();
                        })
                        flowChat.applyEvent(nodeId);
                        break;
                    case 'AgentTransfer':
                        var botId = getUrlVars()["id"].replace('#', '');
                        debugger;
                        var agentTransferHtml = `<div id="dvAgentTransferBox_{{_nodeid_}}"><div class="title-box" style="background-color:#ee1d51;color: white;font-size: large;"><img src="/images/phonetransfer.png" />&nbsp;&nbsp; Agent Transfer
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'2')" class="btn"> <i class="fa fa-edit" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash-can" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvAgentTransferBoxItems_{{_nodeid_}}" class="box"></div></div>`;


                        var nodeId = editor.addNode('AgentTransfer', input, output, pos_x, pos_y, 'AgentTransfer', {}, agentTransferHtml);
                        debugger;
                        $.get("GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=2&botId=" + botId, "", function (bot) {
                            // this.ajaxCall('/Voice/FlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=2&botId=" + botId, "", 'GET', true).done(function (bot) {
                            debugger;
                            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                            bsOffcanvas.show()
                            $('#offcanvasLabel').html("Node Settings");
                            $('#dvControlFlow').html(bot);
                            flowChat.Export();
                        })
                        flowChat.applyEvent(nodeId);
                        break;
                    case 'AudioFileWithGatherDTMF':
                        var botId = getUrlVars()["id"].replace('#', '');
                        var audiofilewithgatherDtmfHtml = `<div id="dvfileWithGatherDtmf_{{_nodeid_}}"><div class="title-box" style="background-color:#00aff0;color: white;font-size: large;"><img src="/images/gatherdtmf.png" />&nbsp;&nbsp;Gather DTMF
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'3')" class="btn"><i class="fa fa-edit" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash-can" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxOptions_{{_nodeid_}}" class="boxNodeContent"></div>
                                    <div id="dvBoxOptionsButton_{{_nodeid_}}" class="box"></div></div>`;
                        output = 0;
                        var nodeId = editor.addNode('AudioFileWithGatherDTMF', input, output, pos_x, pos_y, 'nodeOutputButton', {}, audiofilewithgatherDtmfHtml);
                        $.get("GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=3&botId=" + botId, "", function (bot) {
                            // this.ajaxCall('/Voice/FlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=3&botId=" + botId, "", 'GET', true).done(function (bot) {
                            debugger;
                            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                            bsOffcanvas.show()
                            $('#offcanvasLabel').html("Node Settings");
                            $('#dvControlFlow').html(bot);
                            flowChat.Export();
                        })
                        flowChat.applyEvent(nodeId);
                        break;
                    case 'AudioFileWithDynamicDTMF':
                        var botId = getUrlVars()["id"].replace('#', '');
                        var askQuestionHtml = `<div id="dvfileWithDynamicDtmf_{{_nodeid_}}"><div class="title-box" style="background-color:#F000AF;color: white;font-size: large;"><img src="/images/fixdtmf.png" />&nbsp;&nbsp;Dynamic DTMF
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'4')" class="btn"><i class="fa fa-edit" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash-can" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxDynamicOptions_{{_nodeid_}}" class="box"></div>
                                   </div>`;
                        output = 0;
                        var nodeId = editor.addNode('AudioFileWithDynamicDTMF', input, output, pos_x, pos_y, 'AudioFileWithDynamicDTMF', {}, askQuestionHtml);
                        $.get("GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=4&botId=" + botId, "", function (bot) {
                            //this.ajaxCall('/Voice/FlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=4&botId=" + botId, "", 'GET', true).done(function (bot) {
                            debugger;
                            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                            bsOffcanvas.show()
                            $('#offcanvasLabel').html("Node Settings");
                            $('#dvControlFlow').html(bot);
                            flowChat.Export();
                        })
                        flowChat.applyEvent(nodeId);
                        break;
                    case 'Webhook':
                        debugger;
                        var botId = getUrlVars()["id"].replace('#', '');
                        var webHookUrlHtml = `<div id="dvWebHookUrlBox_{{_nodeid_}}"><div class="title-box" style="background-color:#f39c12;color: white;font-size: large;"><img src="/images/webhook.png" />&nbsp;&nbsp; WebHook Url
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'5')" class="btn"> <i class="fa fa-edit" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash-can" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvBoxWebhookConfig_{{_nodeid_}}" class="box"></div></div>`;
                        output = 0;
                        var nodeId = editor.addNode('Webhook', input, output, pos_x, pos_y, 'Webhook', {}, webHookUrlHtml);
                        $.get("GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=5&botId=" + botId, "", function (bot) {
                            //   this.ajaxCall('/Voice/FlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=5&botId=" + botId, "", 'GET', true).done(function (bot) {
                            debugger;
                            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                            bsOffcanvas.show()
                            $('#offcanvasLabel').html("Node Settings");
                            $('#dvControlFlow').html(bot);
                            flowChat.Export();
                        })
                        flowChat.applyEvent(nodeId);
                        break;
                    case 'TimeValidation':
                        var botId = getUrlVars()["id"].replace('#', '');
                        var timevalidationHtml = `<div id="dvTimeValidationBox_{{_nodeid_}}"><div class="title-box" style="background-color:#AEF000;color: white;font-size: large;"><img src="/images/setcondition.png" />&nbsp;&nbsp; Time Validation
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'6')" class="btn"> <i class="fa fa-edit" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash-can" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvTimeValidationBoxItems_{{_nodeid_}}" class="box"></div></div>`;
                        var nodeId = editor.addNode('TimeValidation', input, output, pos_x, pos_y, 'TimeValidation', {}, timevalidationHtml);
                        $.get("GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=6&botId=" + botId, "", function (bot) {
                            //this.ajaxCall('/Voice/FlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=6&botId=" + botId, "", 'GET', true).done(function (bot) {
                            debugger;
                            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                            bsOffcanvas.show()
                            $('#offcanvasLabel').html("Node Settings");
                            $('#dvControlFlow').html(bot);
                            flowChat.Export();
                        })
                        flowChat.applyEvent(nodeId);
                        break;
                    case 'AutoReply':
                        var botId = getUrlVars()["id"].replace('#', '');
                        var autoreplyHtml = `<div id="dvAutoReplyBox_{{_nodeid_}}"><div class="title-box" style="background-color:#1d6fee;color: white;font-size: large;"><img src="/images/multiplecondition.png" />&nbsp;&nbsp; Auto Reply
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'7')" class="btn"> <i class="fa fa-edit" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash-can" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvAutoReplyBoxItems_{{_nodeid_}}" class="box"></div></div>`;
                        output = 0;
                        var nodeId = editor.addNode('AutoReply', input, output, pos_x, pos_y, 'AutoReply', {}, autoreplyHtml);
                        $.get("GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=7&botId=" + botId, "", function (bot) {
                            //this.ajaxCall('/Voice/FlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=7&botId=" + botId, "", 'GET', true).done(function (bot) {
                            debugger;
                            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                            bsOffcanvas.show()
                            $('#offcanvasLabel').html("Node Settings");
                            $('#dvControlFlow').html(bot);
                            flowChat.Export();
                        })
                        flowChat.applyEvent(nodeId);
                        break;
                    case 'MissedCall':
                        var botId = getUrlVars()["id"].replace('#', '');
                        var timevalidationHtml = `<div id="dvMissedCallBox_{{_nodeid_}}"><div class="title-box" style="background-color:#6f09b0;color: white;font-size: large;"><img src="/images/missedcall.png" />&nbsp;&nbsp; MissedCall
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'8')" class="btn"> <i class="fa fa-edit" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash-can" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvMissedCallBoxItems_{{_nodeid_}}" class="box"></div></div>`;
                        var nodeId = editor.addNode('MissedCall', input, output, pos_x, pos_y, 'MissedCall', {}, timevalidationHtml);
                        $.get("GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=8&botId=" + botId, "", function (bot) {
                            // this.ajaxCall('/Voice/FlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=8&botId=" + botId, "", 'GET', true).done(function (bot) {
                            debugger;
                            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                            bsOffcanvas.show()
                            $('#offcanvasLabel').html("Node Settings");
                            $('#dvControlFlow').html(bot);
                            flowChat.Export();
                        })
                        flowChat.applyEvent(nodeId);
                        break;
                    case 'VoiceRecording':
                        var botId = getUrlVars()["id"].replace('#', '');
                        var timevalidationHtml = `<div id="dvVoiceRecordingBox_{{_nodeid_}}"><div class="title-box" style="background-color:#4AB009;color: white;font-size: large;"><img src="/images/microphone.png" />&nbsp;&nbsp; Voice Recording
                                        <div class="btn-group shortMenu" role="group" aria-label="Basic example">
                                            <a href="javascript:void(0)" id="edit_{{_nodeid_}}" onclick="flowChat.editNode(this.id,'9')" class="btn"> <i class="fa fa-edit" title="Edit Node"></i></a>
                                            <a href="javascript:void(0)" id="delete_{{_nodeid_}}" onclick="flowChat.deleteNode(this.id)" class="btn"><i class="fa fa-trash-can" title="Delete Node"></i></a>
                                        </div>
                                    </div>
                                    <input type="hidden" id="parentId_{{_nodeid_}}" name="parentId_{{_nodeid_}}" value="">
                                    <div id="dvVoiceRecordingBoxItems_{{_nodeid_}}" class="box"></div></div>`;
                        var nodeId = editor.addNode('VoiceRecording', input, output, pos_x, pos_y, 'VoiceRecording', {}, timevalidationHtml);
                        $.get("GetBotFlowPartialView?nodeId=" + nodeId + "&flowType=9&botId=" + botId, "", function (bot) {
                            //this.ajaxCall('/Voice/FlowBuilder/GetBotFlowPartialView?nodeId=' + nodeId + "&flowType=9&botId=" + botId, "", 'GET', true).done(function (bot) {
                            debugger;
                            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
                            bsOffcanvas.show()
                            $('#offcanvasLabel').html("Node Settings");
                            $('#dvControlFlow').html(bot);
                            flowChat.Export();
                        })
                        flowChat.applyEvent(nodeId);
                        break;
                    default:
                }
            }
            else {
                Swal.fire({ title: 'Bot Node Add Request', html: data.message });
            }
        })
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
        debugger;
        editor.on('connectionStart', function (connections) {
            debugger;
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
                debugger;
                var e = window.event;
                //top: 180px;
                //left: 250px;
                $(".node-selection-menu").finish().toggle(100).
                    // In the right position (the mouse)
                    css({
                        top: (e.pageY - 122) + "px",
                        left: (e.pageX - 331) + "px"
                        //top: e.pageY + "px",
                        //left: e.pageX + "px"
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
        debugger;
        // If the menu element is clicked
        var parentNodeId = "c618d0fc-3e5b-4adf-94e9-b5347ab0a44b";
        var botId = getUrlVars()["id"].replace('#', '');
        $(".node-selection-menu li").click(function (event) {
            debugger;
            // This is the triggered action name
            //console.log("pageY: "+event.pageY,"pageX: "+event.pageX)
            switch ($(this).attr("data-action")) {
                // A case for each action. Your actions here
                case "audiofile": flowChat.onFlowAddEdit('AudioFile', event.pageX, event.pageY, true); break;
                case "agenttransfer": flowChat.onFlowAddEdit('AgentTransfer', event.pageX, event.pageY, true); break;
                case "audiofilewithgatherDtmf": flowChat.onFlowAddEdit('AudioFileWithGatherDTMF', event.pageX, event.pageY, true); break;
                case "audiofilewithdynamicDtmf": flowChat.onFlowAddEdit('AudioFileWithDynamicDTMF', event.pageX, event.pageY, true); break;
                case "setTimeValidation": flowChat.onFlowAddEdit('TimeValidation', event.pageX, event.pageY, true); break;
                case "setAutoReply": flowChat.onFlowAddEdit('AutoReply', event.pageX, event.pageY, true); break;
                case "setWebhook": flowChat.onFlowAddEdit('Webhook', event.pageX, event.pageY, true); break;
                case "setMissedCall": flowChat.onFlowAddEdit('MissedCall', event.pageX, event.pageY, true); break;
                case "setVoiceRecording": flowChat.onFlowAddEdit('VoiceRecording', event.pageX, event.pageY, true); break;
            }
            // Hide it AFTER the action was triggered
            $(".node-selection-menu").hide(100);
        });
    },
    //ifRightMenuClick: function () {
    //    debugger;
    //    const parentNodeId = "c618d0fc-3e5b-4adf-94e9-b5347ab0a44b";
    //    const botId = getUrlVars()["id"].replace('#', '');
    //    // Make sure botId is not empty or invalid
    //    if (!botId) {
    //        console.error("Invalid botId");
    //        return;
    //    }
    //    $.ajaxSetup({ async: false });
    //    // Fetch data to check if the child node exists 
    //    $.get("/CheckIsChildNodeExist?nodeId=" + parentNodeId + "&botId=" + botId, function (data) {
    //        // Handle successful response here
    //        debugger;
    //        alert("parentNodeId : " + parentNodeId + " ; botId : " + botId + " ; data : " + data)

    //        $(".node-selection-menu").on("click", "li", function (event) {
    //            debugger;
    //            var action = $(this).attr("data-action");

    //            // Use a map for action-to-function mapping
    //            var actionMap = {
    //                "audiofile": 'audiofile',
    //                "agenttransfer": 'agenttransfer',
    //                "audiofilewithgatherDtmf": 'audiofilewithgatherDtmf',
    //                "audiofilewithdynamicDtmf": 'audiofilewithdynamicDtmf',
    //                "setTimeValidation": 'setTimeValidation',
    //                "setAutoReply": 'setAutoReply',
    //                "setWebhook": 'setWebhook',
    //                "setMissedCall": 'setMissedCall',
    //                "setVoiceRecording": 'setVoiceRecording'
    //            };

    //            var actionType = actionMap[action];
    //            if (actionType) {
    //                flowChat.onFlowAddEdit(actionType, event.pageX, event.pageY, true);
    //            } else {
    //                console.warn("Unknown action: " + action);
    //            }

    //            // Hide the menu after the action is triggered
    //            $(".node-selection-menu").hide(100);
    //        });
    //    });
    //},

    //FORM FUNCTIONALITY
    //SEND MESSAGE
    showSendAMessageForm: function (id) {

        //formApp.cancelAddEditForm();
        var requestNodeId = $("#" + id).parent().parent().parent().attr('id');
        var botId = getUrlVars()["id"].replace('#', '');
        $.get("Voice/FlowBuilder/GetBotFlowPartialView?nodeid=" + requestNodeId + "&flowType=1&botId=" + botId, function (data) {
            $("#drawflow-right-panel").html(data);
            if (bot != null && bot != undefined) {
                welcomeTriggerKeyword = "No trigger message configured please configure any.";
                if (flowChat.isNotEmptyOrNull(bot.TriggerKeywords)) {
                    var welcomeTriggerKeyword = "On Message contains like : " + bot.TriggerKeywords.replaceAll("|", ", ");
                }
                var welcomeNodeHtml = flowChat.getWelcomeNode(welcomeTriggerKeyword);
                flowChat.addNodeToDrawFlow("Welcome_trigger", 140, 250, welcomeNodeHtml, 0);
            }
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
    editNode: function (id, flowType) {
        debugger;
        var node = document.getElementById("node-" + id);
        var requestNodeId = $("#" + "node-" + id).parent().parent().parent().attr('id');
        var botId = getUrlVars()["id"].replace('#', '');
        id = id.replace("edit_", "");
        this.ajaxCall('/Voice/FlowBuilder/GetBotFlowPartialView?nodeId=' + id + "&flowType=" + flowType + "&botId=" + botId, "", 'GET', true).done(function (bot) {
            debugger;
            var bsOffcanvas = new bootstrap.Offcanvas(offCanEventAction)
            bsOffcanvas.show()
            //offCanEventAction.show();
            $('#offcanvasLabel').html("Node Settings");
            $('#dvControlFlow').html(bot);
            flowChat.Export();
        }).fail(function (error, status, log) {
            if (error.status == 200) {
            }
        });

        //var requestNodeId = (id > 0) ? "node-" + id : $("#" + id).parent().parent().parent().attr('id');
        //var flowId = $("#_hflowid").val();
        //if (id > 0) {
        //    $.get("/delete-node?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
        //        if (data.trim() == true) {
        //            if ($(".switcher-wrapper").hasClass("switcher-toggled") == true) {
        //                $(".switcher-wrapper").toggleClass("switcher-toggled");
        //                $("#drawflow-right-panel").html('');
        //            }
        //            flowChat.Export();
        //        }
        //    })
        //}
        //else {
        //    flowChat.getConfirmation("Do you want to delete this node?", function () {
        //        $.get("/delete-node?nodeid=" + requestNodeId + "&flowid=" + flowId, function (data) {
        //            if (data.trim() == true) {
        //                editor.removeNodeId(requestNodeId);
        //                if ($(".switcher-wrapper").hasClass("switcher-toggled") == true) {
        //                    $(".switcher-wrapper").toggleClass("switcher-toggled");
        //                    $("#drawflow-right-panel").html('');
        //                }
        //                flowChat.Export();
        //            }
        //        })
        //    })
        //}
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
                var botId = getUrlVars()["id"].replace('#', '');
                id = id.replace("edit_", "");
                this.ajaxCall('/Voice/FlowBuilder/DeleteNodeFlow?nodeId=' + id + "&botId=" + botId, "", 'GET', true).done(function (data) {
                    debugger;
                    var status = data.message.split(':')[0];
                    var nodeList = data.message.split(':')[1].split(',');
                    if (status == "Success") {
                        for (var i = 0; i < nodeList.length; i++) {
                            debugger;
                            editor.removeNodeId("node-" + nodeList[i]);
                        }
                        flowChat.Export();
                        flowChat.UpdateFlowData();
                        Swal.fire({ title: 'Bot Node Delete Request', html: "Node(s) deleted successfully!" });
                    }
                    else {
                        Swal.fire({ title: 'Bot Node Delete Request', html: data.Message });
                    }
                }).fail(function (error, status, log) {
                    debugger;
                    console.log(error);
                    console.log(log);
                });
            }
        });
    },
    setStartNode: function (id) {
        debugger;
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
        debugger;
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
        debugger;
        var botId = getUrlVars()["id"].replace('#', '');
        var jsondata = JSON.stringify(editor.export());
        $("#_flowdata").val(jsondata);
        var formData = new FormData();
        formData.append("_flowdata", jsondata);
        formData.append("botid", botId);
        $.ajax({
            url: '/Voice/FlowBuilder/UpdateFlowData',
            type: "POST",
            data: formData,
            processData: false,
            contentType: false,
            success: function (data) {
                debugger;
                var btnCloseOffCanvas = document.getElementById('btnCloseOffCanvas');
                btnCloseOffCanvas.click();
                btnCloseOffCanvas.click();
            },
            failure: function (response) {
                debugger;
                // alert(response.responseText);
            },
            error: function (xhr, ajaxOptions, thrownError) {
                debugger;
                //alert(xhr.status);
            }
        });
    },
    TestBot: function () {

        var botId = getUrlVars()["id"].replace('#', '');
        $.get("/Voice/FlowBuilder/TestChatbot?botId=" + botId, function (data) {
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



