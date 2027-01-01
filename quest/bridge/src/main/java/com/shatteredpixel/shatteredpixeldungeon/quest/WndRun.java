/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */


package com.shatteredpixel.shatteredpixeldungeon.quest;

import com.badlogic.gdx.Gdx;
import com.shatteredpixel.shatteredpixeldungeon.Assets;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.Rankings;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.items.Item;
import com.shatteredpixel.shatteredpixeldungeon.messages.Messages;
import com.shatteredpixel.shatteredpixeldungeon.scenes.PixelScene;
import com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite;
import com.shatteredpixel.shatteredpixeldungeon.sprites.HeroSprite;
import com.shatteredpixel.shatteredpixeldungeon.sprites.ItemSprite;
import com.shatteredpixel.shatteredpixeldungeon.sprites.ItemSpriteSheet;
import com.shatteredpixel.shatteredpixeldungeon.tiles.DungeonTileSheet;
import com.shatteredpixel.shatteredpixeldungeon.ui.InventorySlot;
import com.shatteredpixel.shatteredpixeldungeon.ui.RedButton;
import com.shatteredpixel.shatteredpixeldungeon.ui.RenderedTextBlock;
import com.shatteredpixel.shatteredpixeldungeon.ui.Window;
import com.shatteredpixel.shatteredpixeldungeon.windows.WndBag;
import com.watabou.noosa.Game;
import com.watabou.noosa.Image;
import com.watabou.noosa.TextureFilm;

import java.text.NumberFormat;
import java.util.Locale;

/**
 * The run that has just ended, as a picture: the hero and who killed him on the floor where it happened, how far he came and what he
 * wore. All of it is the original's art and words. The player can have it saved; the picture is then the window without its buttons.
 */
class WndRun extends Window {

	private static final int WIDTH = 128, TILE = 32, GAP = 3, SLOT = 20, BUTTON = 16;
	/** whoever pulls the trigger as he dies would close it unseen */
	private static final float MIN_SHOWN = 1f;

	private final UiSurface surface;
	private final BridgeConfig.Pictures pictures;
	private final RedButton save, close;
	private final int pictureHeight;
	private float shown;

	WndRun( Rankings.Record rec, UiSurface surface, BridgeConfig.Pictures pictures ) {
		this.surface = surface;
		this.pictures = pictures;

		float y = stage( rec ) + 2 * GAP;

		String name = Dungeon.hero != null ? Dungeon.hero.className() : rec.heroClass.title();
		y = line( Messages.get( "windows.wndranking$statstab.title", rec.herolevel, name ).toUpperCase( Locale.ENGLISH ), 9, TITLE_COLOR, y );
		y = line( rec.desc(), 7, WHITE, y );
		NumberFormat num = NumberFormat.getInstance( Messages.locale() );
		y = line( Messages.get( "windows.wndranking$statstab." + (rec.ascending ? "ascent" : "depth") ) + ": " + num.format( rec.depth )
				+ "   " + Messages.get( "windows.wndranking$statstab.score" ) + ": " + num.format( rec.score ), 6, 0xCCCCCC, y );

		y = gear( y + 1 ) + GAP;
		y = line( "VR Pixel Dungeon", 5, 0x999999, y );
		pictureHeight = (int)Math.ceil( y - GAP );

		save = new RedButton( "Save picture" ) {
			@Override
			protected void onClick() {
				save();
			}
		};
		close = new RedButton( "Close" ) {
			@Override
			protected void onClick() {
				hide();
			}
		};
		boolean canSave = pictures != null;
		save.visible = save.active = canSave;
		save.setRect( 0, pictureHeight + GAP, 82, BUTTON );
		add( save );
		close.setRect( canSave ? 84 : 0, pictureHeight + GAP, canSave ? WIDTH - 84 : WIDTH, BUTTON );
		add( close );
		resize( WIDTH, pictureHeight + GAP + BUTTON );
	}

	private float line( String text, int size, int color, float y ) {
		RenderedTextBlock t = PixelScene.renderTextBlock( text, size );
		t.maxWidth( WIDTH );
		t.align( RenderedTextBlock.CENTER_ALIGN );
		t.hardlight( color );
		t.setPos( (WIDTH - t.width()) / 2, y );
		PixelScene.align( t );
		add( t );
		return t.bottom() + GAP;
	}

	/** a wall and the floor before it, twice their size, and who stands there */
	private float stage( Rankings.Record rec ) {
		String sheet = Dungeon.level != null ? Dungeon.level.tilesTex() : tiles( rec.depth );
		TextureFilm film = new TextureFilm( sheet, 16, 16 );
		for (int i = 0; i < WIDTH / TILE; i++) {
			tile( sheet, film, i == 1 ? DungeonTileSheet.RAISED_WALL_DECO : DungeonTileSheet.RAISED_WALL, i * TILE, 0 );
			tile( sheet, film, i == 0 ? DungeonTileSheet.FLOOR_DECO : DungeonTileSheet.FLOOR, i * TILE, TILE );
		}
		Image other = other( rec );
		stand( HeroSprite.avatar( rec.heroClass, rec.armorTier ), other == null ? WIDTH / 2f : WIDTH * 0.3f );
		if (other != null) stand( other, WIDTH * 0.7f );
		return 2 * TILE;
	}

	private void tile( String sheet, TextureFilm film, int index, float x, float y ) {
		Image t = new Image( sheet );
		t.frame( film.get( index ) );
		t.scale.set( TILE / 16f );
		t.x = x;
		t.y = y;
		add( t );
	}

	private void stand( Image who, float x ) {
		who.scale.set( Math.min( 2, Math.min( 56 / who.width, 58 / who.height ) ) );
		who.x = x - who.width() / 2;
		who.y = 2 * TILE - 7 - who.height();
		PixelScene.align( who );
		add( who );
	}

	/** who or what ended it: the killer, turned to the hero, or the amulet. Null if it was no creature */
	private static Image other( Rankings.Record rec ) {
		if (rec.win) return new ItemSprite( ItemSpriteSheet.AMULET );
		if (rec.cause == null || !Mob.class.isAssignableFrom( rec.cause )) return null;
		try {
			CharSprite sprite = ((Mob)rec.cause.getDeclaredConstructor().newInstance()).sprite();
			sprite.idle();
			Image i = new Image( sprite );
			i.flipHorizontal = true;
			i.frame( i.frame() );
			return i;
		} catch (Exception e) {
			//some can only be made in their place on a level
			Gdx.app.log( "SPDVR", "no picture of " + rec.cause + ": " + e );
			return null;
		}
	}

	private static String tiles( int depth ) {
		switch ((depth - 1) / 5) {
			case 0: return Assets.Environment.TILES_SEWERS;
			case 1: return Assets.Environment.TILES_PRISON;
			case 2: return Assets.Environment.TILES_CAVES;
			case 3: return Assets.Environment.TILES_CITY;
			default: return Assets.Environment.TILES_HALLS;
		}
	}

	private float gear( float y ) {
		if (Dungeon.hero == null) return y;
		com.shatteredpixel.shatteredpixeldungeon.actors.hero.Belongings b = Dungeon.hero.belongings;
		Item[] worn = { b.weapon, b.armor, b.artifact, b.misc, b.ring };
		int[] empty = { ItemSpriteSheet.WEAPON_HOLDER, ItemSpriteSheet.ARMOR_HOLDER, ItemSpriteSheet.ARTIFACT_HOLDER, ItemSpriteSheet.SOMETHING, ItemSpriteSheet.RING_HOLDER };
		float x = (WIDTH - 5 * SLOT - 4) / 2f;
		for (int i = 0; i < worn.length; i++) {
			InventorySlot s = new InventorySlot( worn[i] != null ? worn[i] : new WndBag.Placeholder( empty[i] ) );
			s.active = false;
			s.setRect( x + i * (SLOT + 1), y, SLOT, SLOT );
			add( s );
		}
		return y + SLOT;
	}

	private void save() {
		boolean ok = false;
		save.visible = close.visible = false;
		resize( WIDTH, pictureHeight );
		try {
			pictures.save( "VR Pixel Dungeon " + new java.text.SimpleDateFormat( "yyyy-MM-dd HH.mm.ss", Locale.ROOT ).format( new java.util.Date() ) + ".png",
					WorldPicture.window( surface, this ) );
			ok = true;
		} catch (Exception e) {
			Gdx.app.error( "SPDVR", "the picture of the run was not saved", e );
		} finally {
			resize( WIDTH, pictureHeight + GAP + BUTTON );
			save.visible = close.visible = true;
		}
		save.text( ok ? "Saved to Pictures" : "Not saved, try again" );
		save.enable( !ok );
	}

	@Override
	public void update() {
		super.update();
		shown += Game.elapsed;
	}

	@Override
	public void onBackPressed() {
		if (shown > MIN_SHOWN) super.onBackPressed();
	}
}
