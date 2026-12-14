import {type ChangeEvent, type SubmitEvent, useEffect, useState} from "react";
import Form from "react-bootstrap/Form";
import Button from "react-bootstrap/esm/Button";
import {apiFetch} from "../api.ts";
import DatePicker from "react-datepicker";
import "react-datepicker/dist/react-datepicker.css";
import {ValidateLotRequest, decimalRegex} from "./validation.ts"
import {type LotProps, type CategoryDto, type ValidateResult} from "../interfaces/LotInterface.ts"

function CreateLot(){
    const  [request, setRequest] = useState<LotProps>({
        name: '',
        description: '',
        category: '',
        categoryId: null,
        startPrice: 0,
        buyoutPrice: 0,
        minStep: 0,
        endAt: null
    });
    const [categories, setCategories] = useState<CategoryDto[]>([]);
    const [categoriesError, setCategoriesError] = useState<string | null>(null);
    const [errors, setErrors] = useState<ValidateResult | null>(null);
    const [submitError, setSubmitError] = useState<string | null>(null);

    useEffect(() => {
        async function loadCategories() {
            try {
                const response = await apiFetch('/Category/GetAllPerentCategory');
                if (!response.ok) {
                    setCategoriesError('Не удалось загрузить категории');
                    return;
                }
                const data: CategoryDto[] = await response.json();
                setCategories(data);
            } catch {
                setCategoriesError('Сервер недоступен');
            }
        }

        void loadCategories();
    }, []);

    async function handleSubmit(event: SubmitEvent<HTMLFormElement>): Promise<void> {
        event.preventDefault();

        const submitter = event.submitter;
        const name = submitter instanceof HTMLButtonElement ? submitter.name : '';

        if (name === 'draft') {
            await apiFetch('/Lot/CreateLot', {
                method: 'POST',
                body: JSON.stringify(request),
            });
        } else if (name === 'publish') {
            const validation = ValidateLotRequest(request);
            setErrors(validation);
            if (validation !== null) {
                return;
            }

            try {
                setSubmitError(null);
                const response = await apiFetch('/Lot/CreateLot', {
                    method: 'POST',
                    body: JSON.stringify({
                        name: request.name,
                        description: request.description,
                        categoryId: Number(request.categoryId),
                        startPrice: request.startPrice,
                        buyoutPrice: request.buyoutPrice,
                        minStep: request.minStep,
                        endAt: request.endAt?.toISOString() ?? null,
                    }),
                });
                if (!response.ok) {
                    setSubmitError('Не удалось сохранить лот');
                }
            } catch {
                setSubmitError('Сервер недоступен');
            }
        }
    }

    function handleChange(event: ChangeEvent<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>) {
        const name = event.target.name;
        let value = event.target.value;

        if (name === 'startPrice' || name === 'buyoutPrice' || name === 'minStep') {
            const char = value[value.length - 1];
            if (char && !isValidChar(char)) {
                value = value.slice(0, -1);
            }
        }

        if (name === 'categoryId') {
            const selected = categories.find(category => String(category.id) === value);
            setRequest(prev => ({
                ...prev,
                categoryId: value === '' ? null : value,
                category: selected?.name ?? '',
            }));
            return;
        }
        else if (name === 'endAt') {
            setRequest(prev => ({
                ...prev,
                endAt: value === '' ? null : new Date(value),
            }));
            return;
        }
        else if (name === 'startPrice')
        {
            setRequest(prev => ({
                ...prev,
                [name]: value === '' ? null : Number(value),
            }));
            setRequest(prev => ({
                ...prev,
                ['buyoutPrice']: value === '' ? null : Number(value),
            }));
            return;
        }
        else if (name === 'buyoutPrice' || name === 'minStep') {
            setRequest(prev => ({
                ...prev,
                [name]: value === '' ? null : Number(value),
            }));
            return;
        }
        else {
            setRequest(prev => ({ ...prev, [name]: value }));
        }
    }

    function isValidChar(char: string): boolean {
        return decimalRegex.test(char);
    }

    return (
        <>
            <h1>Create Lot</h1>
            <Form noValidate onSubmit={handleSubmit}>
                <Form.Group className="mb-3" controlId="form-name">
                    <Form.Label>Название</Form.Label>
                    <Form.Control
                        type="text"
                        name="name"
                        onChange={handleChange}
                        value={request.name ?? ''}
                        isInvalid={errors?.nameError != null}
                    />
                    <Form.Control.Feedback type="invalid">
                        {errors?.nameError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-description">
                    <Form.Label>Описание лота</Form.Label>
                    <Form.Control
                        as="textarea"
                        rows={3}
                        type="text"
                        name="description"
                        onChange={handleChange}
                        value={request.description ?? ''}
                        isInvalid={errors?.descriptionError != null}
                    />
                    <Form.Control.Feedback type="invalid">
                        {errors?.descriptionError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-category">
                    <Form.Label>Категория</Form.Label>
                    <Form.Select
                        name="categoryId"
                        value={request.categoryId ?? ''}
                        onChange={handleChange}
                        isInvalid={errors?.categoryIdError != null}
                    >
                        <option value="">Выберите категорию</option>
                        {categories.map(category => (
                            <option key={category.id} value={category.id}>
                                {category.name}
                            </option>
                        ))}
                    </Form.Select>
                    <Form.Control.Feedback type="invalid">
                        {errors?.categoryIdError}
                    </Form.Control.Feedback>
                    {categoriesError !== null && <Form.Text className="text-danger">{categoriesError}</Form.Text>}
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-start-price">
                    <Form.Label>Стартовая цена</Form.Label>
                    <Form.Control
                        type="number"
                        min={0}
                        step="0.01"
                        name="startPrice"
                        onChange={handleChange}
                        value={request.startPrice ?? ''}
                        isInvalid={errors?.startPriceError != null}
                    />
                    <Form.Control.Feedback type="invalid">
                        {errors?.startPriceError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-buyout-price">
                    <Form.Label>Цена выкупа лота</Form.Label>
                    <Form.Control
                        type="number"
                        min={0}
                        step="0.01"
                        name="buyoutPrice"
                        onChange={handleChange}
                        value={request.buyoutPrice ?? ''}
                        isInvalid={errors?.buyoutError != null}
                    />
                    <Form.Control.Feedback type="invalid">
                        {errors?.buyoutError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-min-step">
                    <Form.Label>Минимальный шаг ставки</Form.Label>
                    <Form.Control
                        type="number"
                        min={0}
                        step="0.01"
                        name="minStep"
                        onChange={handleChange}
                        value={request.minStep ?? ''}
                        isInvalid={errors?.minStepError != null}
                    />
                    <Form.Control.Feedback type="invalid">
                        {errors?.minStepError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-end-at">
                    <Form.Label>Окончание торгов</Form.Label>
                    <DatePicker
                        selected={request.endAt}
                        onChange={(date: Date | null) =>
                            setRequest(prev => ({ ...prev, endAt: date }))
                        }
                        showTimeSelect
                        timeFormat="HH:mm"
                        timeIntervals={15}
                        dateFormat="dd.MM.yyyy HH:mm"
                        minDate={new Date()}
                        placeholderText="Выберите дату и время"
                        className={`form-control${errors?.endAtError != null ? ' is-invalid' : ''}`}
                        wrapperClassName="d-block w-100"
                    />
                    {errors?.endAtError != null && (
                        <div className="invalid-feedback d-block">{errors.endAtError}</div>
                    )}
                </Form.Group>
                <Button variant="outline-secondary" name="draft" type="submit">
                    Сохранить черновик
                </Button>{' '}
                <Button variant="primary" type="submit" name="publish">
                    Сохранить и опубликовать
                </Button>
                {submitError !== null && <Form.Text className="text-danger d-block mt-2">{submitError}</Form.Text>}
            </Form>
        </>
    )
}

export default CreateLot;