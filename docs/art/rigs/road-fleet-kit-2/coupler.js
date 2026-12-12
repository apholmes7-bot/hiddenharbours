function fifthWheel({g,box,bar,facts},y){
  box('iron',-.349,.349,y-.15,y+.15,.895,1.112);
  box('steel',-.45,.45,y+.06,y+.4,1.112,1.18);
  for(const t of [-1,1]){
    box('steel',t*.06,t*.45,y-.4,y+.06,1.112,1.18);
    bar('iron',[t*.267,y-.383,1.12],[t*.267,y-.62,1.0],.116);
  }
  bar('steel',[-.78,y,1.08],[-.315,y,1.08],.038);
  box('redPaint',-.822,-.773,y-.094,y+.094,1.042,1.113);
  facts.fifth={coupling_point:[0,y,1.18],plate:{y:[y-.4,y+.4],half_width:.45,top_z:1.18},
    slot:{opens:'aft',centre_x:0,half_width:.06,reach_y:[y-.4,y]},
    ramps:{from_y:y-.4,to:[y-.62,1]},release_handle:{pos:[-.78,y,1.08],side:'street'},
    offset_from_tandem_centre_m:y-g.axR,trailer_deck_z_when_coupled:1.18};
}
