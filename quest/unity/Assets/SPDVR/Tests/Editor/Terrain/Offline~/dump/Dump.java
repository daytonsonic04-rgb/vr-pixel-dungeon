/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

// Writes the levels in Levels~ from the unmodified game code, without a window and without touching any saves.
// Compile and run against the desktop classes: javac -cp <classpath> -d <out> Dump.java; java -Djava.awt.headless=true -cp <out>:<classpath> Dump <folder>
import com.badlogic.gdx.*;import com.badlogic.gdx.backends.lwjgl3.*;import com.badlogic.gdx.graphics.*;import com.badlogic.gdx.files.FileHandle;
import com.shatteredpixel.shatteredpixeldungeon.*;import com.shatteredpixel.shatteredpixeldungeon.actors.*;import com.shatteredpixel.shatteredpixeldungeon.actors.hero.*;
import com.shatteredpixel.shatteredpixeldungeon.levels.*;import com.shatteredpixel.shatteredpixeldungeon.levels.traps.*;import com.shatteredpixel.shatteredpixeldungeon.tiles.*;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.npcs.*;
import com.watabou.noosa.*;import com.watabou.utils.*;import java.io.*;import java.lang.reflect.*;import java.util.*;
public class Dump{
 static Object prox(Class<?>... c){return Proxy.newProxyInstance(Dump.class.getClassLoader(),c,(p,m,a)->{Class<?> r=m.getReturnType();
  if(m.getName().equals("log")||m.getName().equals("error")){System.err.println(Arrays.toString(a));return null;}
  if(m.getName().equals("getType"))return Application.ApplicationType.Desktop; if(m.getName().equals("postRunnable")){return null;}
  if(m.getName().equals("glGenTexture"))return 1; if(m.getName().equals("hashCode"))return 1;if(m.getName().equals("equals"))return p==a[0];
  if(r==int.class)return 0;if(r==long.class)return 0L;if(r==boolean.class)return false;if(r==float.class)return 0f;if(r==String.class)return "";return null;});}
 static class Prefs implements Preferences{HashMap<String,Object> m=new HashMap<>();
  public Preferences putBoolean(String k,boolean v){m.put(k,v);return this;}public Preferences putInteger(String k,int v){m.put(k,v);return this;}public Preferences putLong(String k,long v){m.put(k,v);return this;}public Preferences putFloat(String k,float v){m.put(k,v);return this;}public Preferences putString(String k,String v){m.put(k,v);return this;}public Preferences put(Map<String,?> v){m.putAll(v);return this;}
  public boolean getBoolean(String k){return getBoolean(k,false);}public int getInteger(String k){return getInteger(k,0);}public long getLong(String k){return getLong(k,0);}public float getFloat(String k){return getFloat(k,0);}public String getString(String k){return getString(k,"");}
  public boolean getBoolean(String k,boolean d){return (Boolean)m.getOrDefault(k,d);}public int getInteger(String k,int d){return (Integer)m.getOrDefault(k,d);}public long getLong(String k,long d){return (Long)m.getOrDefault(k,d);}public float getFloat(String k,float d){return (Float)m.getOrDefault(k,d);}public String getString(String k,String d){return (String)m.getOrDefault(k,d);}
  public Map<String,?> get(){return m;}public boolean contains(String k){return m.containsKey(k);}public void clear(){m.clear();}public void remove(String k){m.remove(k);}public void flush(){}}
 static Object fld(Object o,Class<?> c,String n)throws Exception{Field f=c.getDeclaredField(n);f.setAccessible(true);return f.get(o);}
 static void set(Class<?> c,String n,Object v)throws Exception{Field f=c.getDeclaredField(n);f.setAccessible(true);f.set(null,v);}
 public static void main(String[] a)throws Exception{
  Gdx.app=(Application)prox(Application.class);Gdx.files=new Lwjgl3Files();Gdx.gl=Gdx.gl20=(GL20)prox(GL20.class);Gdx.audio=(Audio)prox(Audio.class);Gdx.graphics=(Graphics)prox(Graphics.class);Gdx.input=(Input)prox(Input.class);
  com.badlogic.gdx.utils.GdxNativesLoader.load();
  SPDSettings.set(new Prefs());FileUtils.setDefaultFileProperties(Files.FileType.Absolute,new File("data").getAbsolutePath()+"/");
  com.watabou.noosa.Game.version="4.0.4";com.watabou.noosa.Game.versionCode=896;
  File out=new File(a[0]);out.mkdirs();
  long[] seeds=new long[a.length-1];for(int i=1;i<a.length;i++)seeds[i-1]=Long.parseLong(a[i]);
  for(long seed:seeds){
   GamesInProgress.selectedClass=HeroClass.WARRIOR;Dungeon.seed=seed;Dungeon.init();
   for(int depth=1;depth<=27;depth++)go(out,seed,depth,0,0);
   set(Blacksmith.Quest.class,"type",1);go(out,seed,12,1,1);set(Blacksmith.Quest.class,"type",2);go(out,seed,13,1,2);
   go(out,seed,17,1,0);
  }}
 static void go(File out,long seed,int depth,int branch,int t){
  try{Dungeon.depth=depth;Dungeon.branch=branch;Level l=Dungeon.newLevel();Dungeon.level=l;PathFinder.setMapSize(l.width(),l.height());
   int pos=l.entrance();if(pos<0||pos>=l.length())pos=l.getTransition(null).cell();Dungeon.hero.pos=pos;
   write(new File(out,String.format("s%d_d%02d_b%d.lvl",seed,depth,branch)),l,pos);
   if(l instanceof PrisonBossLevel||l instanceof CavesBossLevel||l instanceof HallsBossLevel||l instanceof CityBossLevel)late(out,seed,depth,l,pos);
  }catch(Throwable e){System.out.println("FAIL d"+depth+" b"+branch);e.printStackTrace(System.out);}}
 static void late(File out,long seed,int depth,Level l,int pos)throws Exception{
  if(l instanceof PrisonBossLevel)for(String st:new String[]{"Pause","Arena","End"}){Method m=PrisonBossLevel.class.getDeclaredMethod("setMap"+st);m.setAccessible(true);m.invoke(l);l.buildFlagMaps();l.cleanWalls();
    Dungeon.hero.pos=st.equals("Arena")?10+8*32:14+5*32; write(new File(out,String.format("s%d_d%02d_b0_%s.lvl",seed,depth,st)),l,Dungeon.hero.pos);}
  if(l instanceof HallsBossLevel){l.map[l.exit()]=Terrain.EXIT;l.buildFlagMaps();l.cleanWalls();write(new File(out,String.format("s%d_d%02d_b0_Won.lvl",seed,depth)),l,pos);}
 }
 static void write(File f,Level l,int pos)throws Exception{
  DungeonTileSheet.setupVariance(l.map.length,Dungeon.seedCurDepth());
  l.updateFieldOfView(Dungeon.hero,l.heroFOV);
  PrintWriter w=new PrintWriter(f);int W=l.width();
  w.println("level "+Dungeon.depth+" "+Dungeon.branch+" "+l.getClass().getSimpleName()+" "+W+" "+l.height()+" "+l.tilesTex()+" "+l.waterTex()+" "+(l.feeling==null?0:l.feeling.ordinal())+" "+l.viewDistance+" "+pos+" "+l.exit());
  int[] base=new int[l.length()];Arrays.fill(base,-9);
  try{DungeonTerrainTilemap tm=new DungeonTerrainTilemap();Method m=DungeonTerrainTilemap.class.getDeclaredMethod("getTileVisual",int.class,int.class,boolean.class);m.setAccessible(true);
   for(int i=0;i<base.length;i++){try{base[i]=(Integer)m.invoke(tm,i,l.map[i],false);}catch(InvocationTargetException e){base[i]=-9;}}}catch(Throwable e){e.printStackTrace(System.out);}
  w.print("terrain");for(int i=0;i<l.length();i++)w.print(" "+(l.map[i]));w.println();
  w.print("discoverable");for(int i=0;i<l.length();i++)w.print(l.discoverable[i]?" 1":" 0");w.println();
  w.print("fov");for(int i=0;i<l.length();i++)w.print(l.heroFOV[i]?" 1":" 0");w.println();
  w.print("variance");for(int i=0;i<l.length();i++)w.print(" "+DungeonTileSheet.tileVariance[i]);w.println();
  w.print("base");for(int i=0;i<l.length();i++)w.print(" "+base[i]);w.println();
  for(Trap t:l.traps.valueList())w.println("trap "+t.pos+" "+t.color+" "+t.shape+" "+(t.active?1:0)+" "+(t.visible?1:0));
  int id=0;for(int layer=0;layer<3;layer++){List<CustomTilemap> c=layer==0?l.customTiles:layer==1?l.customTerrain:l.customWalls;
   for(CustomTilemap v:c)try{Tilemap tm=v.create();int[] d=null;int cols=0;for(Class<?> k=tm.getClass();k!=null;k=k.getSuperclass())try{d=(int[])fld(tm,k,"data");cols=(Integer)fld(tm,k,"mapWidth");break;}catch(NoSuchFieldException e){}
    w.print("custom "+(id++)+" "+layer+" "+v.getClass().getName().replaceAll(".*[.$]","")+" "+fld(v,CustomTilemap.class,"texture")+" "+v.tileX+" "+v.tileY+" "+cols+" "+(d.length/cols));for(int x:d)w.print(" "+x);w.println();
   }catch(Throwable e){System.out.println("custom fail "+v.getClass());e.printStackTrace(System.out);}}
  w.close();System.out.println(f.getName()+" "+l.getClass().getSimpleName()+" "+W+"x"+l.height()+" feeling="+l.feeling+" custom="+id);}
}
