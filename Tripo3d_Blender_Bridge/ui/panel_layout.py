"""Panel content layout consuming values supplied by the host adapter."""
import logging
import math
import bpy
import gpu
from ..core.bind_errors import MSG_PORT_IN_USE
from .log_text import layout_logs
from .panel_progress import draw_transfer_progress
from .panel_painter import (YELLOW, WHITE, TEXT, MUTED, DIM, GREEN, BG, SEPARATOR,
                          ACTION_BUTTON_SIZE, ACTION_ICON_SIZE, ACTION_LABEL_GAP,
                          CONTENT_PADDING, tr)


def _action_column_x(width):
    return width - CONTENT_PADDING - ACTION_BUTTON_SIZE


def draw_main(p, s, *, status, connection_states, port_progress, transfer,
              metadata, records, cache_dir, preview, demo_assets, draw_footer):
    SHOW_ACCOUNT_SECTION, SHOW_CLOUD_ASSETS_SECTION, SHOW_SETTINGS_SECTION = preview
    ConnectionState = connection_states
    bl_info = metadata
    DEMO_ASSETS = demo_assets
    w=p.w
    left=CONTENT_PADDING
    right=w-left
    content_width=right-left
    # Current official symbol/wordmark, with the same proportions and gap as
    # the Studio/site header. Never reconstruct the wordmark with a UI font.
    symbol_size,wordmark_height,logo_gap=36,18,8
    wordmark_width=wordmark_height*496/90
    logo_scale=min(1,max(0,content_width)/(symbol_size+logo_gap+wordmark_width))
    symbol_size*=logo_scale;wordmark_height*=logo_scale
    wordmark_width*=logo_scale;logo_gap*=logo_scale
    logo_x=(w-symbol_size-logo_gap-wordmark_width)/2
    if logo_scale>0:
        p.image(logo_x,(44-symbol_size)/2,symbol_size,symbol_size,'brand-symbol.png')
        p.image(logo_x+symbol_size+logo_gap,(44-wordmark_height)/2,wordmark_width,wordmark_height,'brand-wordmark.png')
    p.rect(left,64,content_width,1,SEPARATOR)
    if SHOW_ACCOUNT_SECTION:
        if s.logged_in:
            p.image(20,92,32,32,'avatar.png')
            p.rect(44,116,10,10,BG,5);p.rect(46,118,6,6,'#10b981',3)
            namew=p.text(62,89,'Art Director',13,WHITE,True)
            p.rect(68+namew,89,32,17,YELLOW,3)
            p.text(84+namew,89,'PRO',9,'#161618',True,align='center',box_height=17)
            credits_width=p.icon_label('credit-card',62,114,tr('{count} Credits').format(count=2450),10,MUTED,height=18,icon_size=12,gap=4,mono=True,icon_color=YELLOW)
            separator_x=62+credits_width+12
            separator_width=p.text(separator_x,114,'|',11,DIM,box_height=18)
            p.icon_label('sparkles',separator_x+separator_width+12,114,tr('{count} Assets').format(count=14),10,MUTED,height=18,icon_size=12,gap=6,mono=True,icon_color=DIM)
            p.hit('account',20,84,w-65,48)
        else:
            p.text(w/2,91,tr('Unlock AI 3D Generation'),14,WHITE,True,align='center')
            p.button('login',20,117,w-40,30,'Sign In to TRIPO AI','log-in',accent=True)
    connection_y=154 if SHOW_ACCOUNT_SECTION else 80
    port,progress=port_progress
    connected=status.state==ConnectionState.CONNECTED
    listening=status.state==ConnectionState.LISTENING
    issue=getattr(status,'connection_issue','')
    label=('Port in use' if issue==MSG_PORT_IN_USE else 'Connection error' if issue else
           'Connected' if connected else 'Waiting for connection' if listening else 'Disconnected')
    color=GREEN if connected else YELLOW if listening else '#fb7185'
    icon_size,icon_gap=16,8
    action_x=_action_column_x(w)
    label_y=connection_y
    status_right=action_x-ACTION_LABEL_GAP if bl_info.get('doc_url') else right
    p.icon_label('globe-check',left,connection_y,label,None,color,height=28,icon_size=icon_size,gap=icon_gap,icon_color=MUTED,width=max(0,status_right-left-icon_size-icon_gap))
    if bl_info.get('doc_url'):
        tutorial_y=label_y+(28-ACTION_BUTTON_SIZE)/2
        p.button('tutorial',action_x,tutorial_y,ACTION_BUTTON_SIZE,ACTION_BUTTON_SIZE,icon='circle-question-mark',icon_size=ACTION_ICON_SIZE,icon_opacity=1.0,fit_icon=True,icon_color=MUTED)
        s.tooltip_hints['tutorial']=(action_x,tutorial_y,ACTION_BUTTON_SIZE,ACTION_BUTTON_SIZE,tr('Open tutorial'))
    if issue:
        issue_text=tr(issue).format(**status.connection_issue_params)
        detail_height=p.wrapped_text(left,label_y+30,issue_text,11,'#fb7185',content_width)
        label_y+=max(0,detail_height-18)
    else:
        p.text(left,label_y+30,tr('Server running on port: {port}' if connected or listening else 'Server not listening: {port}').format(port=port),11,MUTED,mono=True,width=content_width)
    draw_transfer_progress(p, s.progress, transfer, left=left, top=label_y+55,
                           width=content_width, fallback_percent=progress)
    y=label_y+116
    s.asset_clip=None
    if SHOW_CLOUD_ASSETS_SECTION and s.logged_in:
        p.section('assets',y,'My Cloud Assets','box',s.assets_open)
        if s.assets_open:
            p.button('upload',w-140,y+11,28,icon='upload',selected=True)
            p.button('refresh_assets',w-106,y+11,28,icon='refresh',icon_size=18)
            p.button('grid',w-72,y+11,25,icon='layout-grid',selected=s.grid)
            p.button('list',w-47,y+11,25,icon='list',selected=not s.grid)
            p.rect(24,y+49,w-48,29,'#1c1c1e',5,YELLOW if s.focus=='search' else '#343438')
            p.icon('search',33,y+57,12,DIM)
            p.text(55,y+49,s.search+('|' if s.focus=='search' else '') if s.search or s.focus=='search' else tr('Search assets...'),11,TEXT if s.search else DIM,width=w-90,box_height=29)
            p.hit('search',24,y+49,w-48,29)
            gy=y+91
            gh=256
            s.asset_clip=(20,gy,w-40,gh)
            filtered=[(i,item) for i,item in enumerate(DEMO_ASSETS) if s.search.lower() in item[0].lower()]
            cardw=(w-48)/2
            cardh=cardw*.75+47
            total=math.ceil(len(filtered)/2)*(cardh+8) if s.grid else len(filtered)*50
            s.asset_scroll=min(max(0,s.asset_scroll),max(0,total-gh))
            p.clip(20,gy,w-40,gh)
            if not filtered:p.text(w/2,gy+65,tr('No matching assets found.'),11,DIM,align='center')
            for index,(asset_index,item) in enumerate(filtered):
                name,tag,fmt,polys,rig=item
                if s.grid:
                    x=20+(index%2)*(cardw+8)
                    cy=gy+(index//2)*(cardh+8)-s.asset_scroll
                    if cy+cardh<gy or cy>gy+gh:continue
                    p.rect(x,cy,cardw,cardh,'#26262a',7,'#38383d')
                    # Clip thumbnails to card bounds; thumbnails themselves come from the reference.
                    p.image(x+1,cy+1,cardw-2,cardw*.75,'asset-'+str(asset_index+1)+'.jpg')
                    p.button('asset:'+str(asset_index),x+cardw-31,cy+cardw*.75-30,24,24,icon='download',accent=True)
                    p.text(x+7,cy+cardw*.75+5,name,11,WHITE,True,width=cardw-14)
                    bx=x+7
                    for badge in (tag,'PBR','4K')+(('Rigged',) if rig else ()):
                        bw=p.badge(bx,cy+cardw*.75+25,badge,
                                   YELLOW if badge==tag else GREEN if badge=='Rigged' else MUTED,
                                   '#514723' if badge==tag else '#16362e' if badge=='Rigged' else '#1c1c1f',
                                   '#8a7024' if badge==tag else '#343438')
                        bx+=bw+4
                else:
                    cy=gy+index*50-s.asset_scroll
                    if cy+46<gy or cy>gy+gh:continue
                    p.rect(20,cy,w-44,46,'#26262a',5,'#38383d')
                    p.image(25,cy+3,40,40,'asset-'+str(asset_index+1)+'.jpg')
                    p.text(73,cy+6,name,11,TEXT,width=w-140)
                    p.text(73,cy+25,fmt+'   '+polys+' polys',9,DIM,mono=True)
                    p.button('asset:'+str(asset_index),w-57,cy+9,28,icon='download')
            p.unclip()
            # Discard off-viewport image-card hit targets before registering outer controls.
            s.hits=[(key,rect) for key,rect in s.hits if not key.startswith('asset:') or (rect[1]>=gy and rect[1]+rect[3]<=gy+gh)]
            if total>gh:
                p.rect(w-22,gy,3,gh,'#2c2c30',1)
                thumb=max(20,gh*gh/total)
                p.rect(w-22,gy+(gh-thumb)*s.asset_scroll/(total-gh),3,thumb,'#64646e',1)
            p.button('web',20,gy+gh+12,w-40,27,'Manage Assets in Tripo Web','external-link')
            y=gy+gh+54
        else:y+=48
    if SHOW_SETTINGS_SECTION:
        p.section('settings',y,'Settings','settings',s.settings_open)
        if s.settings_open:
            p.text(20,y+45,tr('Cache Directory'),12,MUTED,box_height=28)
            p.button('edit_cache',w-82,y+45,28,icon='square-pen')
            p.button('clean_cache',w-48,y+45,28,icon='brush',danger=True)
            p.rect(20,y+81,w-74,28,'#1c1c1f',4,'#38383e')
            cache=str(cache_dir)
            p.text(29,y+81,cache if len(cache)<44 else '…'+cache[-42:],11,TEXT,mono=True,width=w-98,box_height=28)
            p.button('open_cache',w-48,y+81,28,icon='folder')
            y+=128
        else:y+=48
    p.section('logs',y,'Log','terminal',s.log_open)
    p.button('clear_logs',_action_column_x(w),y+13,ACTION_BUTTON_SIZE,ACTION_BUTTON_SIZE,icon='trash',icon_size=ACTION_ICON_SIZE,icon_opacity=1.0,fit_icon=True,icon_color=MUTED)
    s.tooltip_hints['clear_logs']=(_action_column_x(w),y+13,ACTION_BUTTON_SIZE,ACTION_BUTTON_SIZE,tr('Clear log'))
    if s.log_open:
        p.rect(left,y+50,content_width,128,'#161618',4,'#27272b')
        s.log_clip=(left,y+50,content_width,128)
        p.clip(left+7,y+57,content_width-14,114)
        records=tuple(records)
        timestamp_width=math.ceil(p.text_layout('00:00:00',8,mono=True)[2])
        log_text_x=left+8+timestamp_width+8
        selection=s.log_selection
        layout_key=(records,log_text_x,right,p.scale)
        if s.log_layout_key!=layout_key:
            text,s.log_lines=layout_logs(records,max(1,right-log_text_x-10),
                                        lambda value:p.text_layout(value,9,mono=True)[2],
                                        continuation_width=max(1,content_width-18))
            selection.sync(text)
            s.log_layout_key=layout_key
        max_scroll=max(0,len(s.log_lines)*18-110)
        if s.log_scroll or selection.active:
            s.log_scroll+=max_scroll-s.log_max_scroll
        s.log_max_scroll=max_scroll
        s.log_scroll=min(max(0,s.log_scroll),max_scroll)
        start=y+60-max_scroll+s.log_scroll
        selection.rows=[]
        selected_start,selected_end=selection.bounds
        for i,line in enumerate(s.log_lines):
            ly=start+i*18
            if ly+18<y+57 or ly>y+171:continue
            edges=[]
            message_x=log_text_x if line.timestamp else left+8
            runs=[(left+8,line.timestamp,line.stamp_start,8,1,MUTED)] if line.timestamp else []
            runs.append((message_x,line.message,line.message_start,9,0,
                         '#fb7185' if line.level>=logging.ERROR else YELLOW if line.level>=logging.WARNING else MUTED))
            for rx,value,source,size,dy,color in runs:
                positions=p.text_edges(value,size,mono=True)
                edges.extend((rx+px,source+index) for index,px in enumerate(positions))
                lo=max(selected_start,source)-source
                hi=min(selected_end,source+len(value))-source
                if hi>lo:
                    theme=bpy.context.preferences.themes[0].user_interface.wcol_text
                    previous_blend=gpu.state.blend_get()
                    try:
                        gpu.state.blend_set('ALPHA')
                        p.rect(rx+positions[lo],ly,positions[hi]-positions[lo],18,theme.item)
                    finally:
                        gpu.state.blend_set(previous_blend)
                p.text(rx,ly+dy,value,size,color,mono=True)
            selection.rows.append((ly,edges))
        if not records:p.text(left+10,y+63,tr('No active logs. Terminal ready.'),11,DIM,mono=True)
        p.unclip()
        y+=196
    else:y+=48
    s.content_height=y+draw_footer(p,y)
    s.page_scroll=0


