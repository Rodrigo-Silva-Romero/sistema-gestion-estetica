import React from 'react'
import './filter.css'
import { SelectForm } from '../inputs/SelectForm'
import { InputDateFinal } from '../inputs/InputDateFinal'
import { ButtonSubmit } from '../buttons/ButtonSubmit'


export const FilterBusquedaSelect = ({ actionOnSubmit, onReset, label1, label2, name1, name2, options, defaultValueSelect }) => {
    const handleReset = (e) => {
        e.currentTarget.form.reset();
        onReset?.();
    };

    return (
        <div className='container_filter_busqueda'>

            <form className='form_busqueda' onSubmit={actionOnSubmit}>

                <div className='container_content_form_filter'>
                    <SelectForm id={name1} labelDescription={label1} name={name1} options={options} defaultValue={defaultValueSelect} style_from_Group='form_group_busqueda' style_input={"input_form_busqueda"} />

                    <InputDateFinal id={name2} label={label2} name={name2} style_from_Group={"form_group_busqueda "} style_input={"input_form_busqueda"} />

                    <div className="form_group">
                        <div className='div_space'></div>
                        <ButtonSubmit value={"Buscar"} btn_variant={"btn_secondary"} width_btn="btn_big" />
                    </div>

                    {onReset && (
                        <div className="form_group">
                            <div className='div_space'></div>
                            <button type="button" className="btn_base btn_tertiary btn_big" onClick={handleReset}>Ver todos</button>
                        </div>
                    )}
                </div>

            </form>

        </div>
    );
}

